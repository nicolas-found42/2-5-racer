#!/usr/bin/env python3
"""Extract Forza Motorsport 4 physics database (forza4_physics.bin v2) from FM4 Disc 1 media.

Reads directly from FM4 Disc 1 source files plus the version-controlled catalog manifest:
  - Media/db/gamedb.slt (503 cars, 9 tire compounds, 36 tire friction curves, 21-pt camber
    and 11-pt speed affect curves, stock upgrades, forced induction, electric/hybrid motors,
    stock wing/bumper aero including lateral drag, brakes/ABS, front/center/rear LSD, springs)
  - Media/physics/PhysicsSettings.ini (tick rate, BrakeInputScale, ControllerDelays,
    SidewallScalePeakSA, FrictionTorqueMod scales & mass clamps, HighSpeedDrag, collision yaw)
  - Media/physics/surfaceTypes.xml (Car-HardWorld elasticity/friction, Grass friction & peak SA)
  - tools/forza4_catalog_map.json (authoritative catalog_id -> FM4 MediaName manifest)

Notes on provenance:
  - Vehicle/tire/global values are extracted directly from the Disc 1 files above.
  - CG height is not stored directly in gamedb.slt and is estimated geometrically from
    Data_Car stock ride height + 0.27 * Data_CarBody pristine bounding-box height.
  - Turbocharged stock torque curves bake full-boost steady-state scale (MaxScale - (1 - RobScale))
    rather than dynamic turbo spool lag.

Usage:
  python3 tools/extract_forza4_physics.py                # rebuild forza4_physics.bin
  python3 tools/extract_forza4_physics.py --check        # verify binary matches extractor output
"""

from __future__ import annotations

import argparse
import json
import math
import sqlite3
import struct
import sys
import xml.etree.ElementTree as ET
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
DEFAULT_FM4_MEDIA = ROOT.parent / "carmodels/games/forza-4/cars/disc1/Media"
DEFAULT_OUT = ROOT / "csharp/src/Racer.Core/Assets/forza4_physics.bin"
CATALOG_PATH = ROOT / "csharp/src/Racer.Core/Assets/catalog.json"
DEFAULT_MAP_PATH = ROOT / "tools/forza4_catalog_map.json"

MAGIC = b"FM4P"
VERSION = 2
TORQUE_SAMPLES = 64
CAMBER_SAMPLES = 21
SPEED_SAMPLES = 11
FI_TABLES = (
    "List_UpgradeEngineCSC",
    "List_UpgradeEngineDSC",
    "List_UpgradeEngineTurboSingle",
    "List_UpgradeEngineTurboTwin",
    "List_UpgradeEngineTurboQuad",
)


def parse_physics_settings(path: Path) -> dict[str, float]:
    out: dict[str, float] = {}
    for raw in path.read_text(encoding="utf-8", errors="replace").splitlines():
        line = raw.strip()
        if not line or line.startswith(("#", ";", "//")):
            continue
        parts = line.split()
        if len(parts) < 2:
            continue
        key, val = parts[0], parts[1].rstrip("fF")
        try:
            out[key] = float(val)
        except ValueError:
            continue
    return out


def parse_surface_types(path: Path) -> dict[str, float]:
    tree = ET.parse(path)
    root = tree.getroot()
    out: dict[str, float] = {}
    for node in root.findall(".//CategoryToCategoryParams/Node"):
        if node.attrib.get("Category0") == "Car" and node.attrib.get("Category1") == "HardWorld":
            out["HardWorldFriction"] = float(node.attrib["FrictionCoefficient"])
            out["HardWorldElasticity"] = float(node.attrib["Elasticity"])
    el = root.find("SurfaceTypes/Grass")
    if el is not None:
        fr = el.find("Friction")
        if fr is not None:
            for child in fr:
                val = child.attrib.get("value")
                if val is not None:
                    try:
                        out[f"Grass.{child.tag}"] = float(val)
                    except ValueError:
                        pass
    return out


def extract_globals(ini: dict[str, float], surf: dict[str, float]) -> list[float]:
    return [
        ini["CarPhysicsUpdateHz"],
        ini["BrakeBiasOffsetRear"],
        ini["NoABSSlipDefFrontNoSteer"],
        ini["NoABSSlipDefFrontFullSteer"],
        ini["NoABSSlipDefRearNoSteer"],
        ini["NoABSSlipDefRearFullSteer"],
        ini["NormRearSlipAngleToCountersteer"],
        ini["SteerDefCountersteerRate"],
        ini["SteerDefDynSteerFindPeakRate"],
        5.0,  # Data_Car.SteerSpeedSensitiveMinMaxAngle (universal 5.0 deg across all 503 rows)
        ini["BrakeInputScale\\BrakeInputScaleInput2"],
        ini["BrakeInputScale\\BrakeInputScaleOutput1"],
        ini["BrakeInputScale\\BrakeInputScaleOutput2"],
        ini["BrakeInputScale\\BrakeInputScaleOutput3"],
        ini["ControllerDelays\\AccelDelaySpeed"],
        ini["ControllerDelays\\BrakeDelaySpeed"],
        ini["ControllerDelays\\HandBrakeDelaySpeed"],
        ini["SidewallScalePeakSA\\TireSidewall0"],
        ini["SidewallScalePeakSA\\TireSidewall1"],
        ini["SidewallScalePeakSA\\TireSidewallScalePeakSASR0"],
        ini["SidewallScalePeakSA\\TireSidewallScalePeakSASR1"],
        ini["SidewallScalePeakSA\\TireClampHeavyPeakSALow"],
        ini["SidewallScalePeakSA\\TireClampHeavyPeakSAHigh"],
        ini["GraphicsSteeringFilter\\SteeringMaxDegreePerSec"],
        ini["FrictionTorqueMod\\Mass0KG"],
        ini["FrictionTorqueMod\\Mass1KG"],
        ini["FrictionTorqueMod\\NoAssists0\\CosYawAngle0"],
        ini["FrictionTorqueMod\\NoAssists0\\CosYawAngle1"],
        ini["FrictionTorqueMod\\NoAssists0\\TurnScale0"],
        ini["FrictionTorqueMod\\NoAssists0\\TurnScale1"],
        ini["FrictionTorqueMod\\NoAssists0\\StraightenScale0"],
        ini["FrictionTorqueMod\\NoAssists0\\StraightenScale1"],
        ini["FrictionTorqueMod\\NoAssists0\\TurnClamp0"],
        ini["FrictionTorqueMod\\NoAssists0\\TurnClamp1"],
        ini["FrictionTorqueMod\\NoAssists1\\TurnClamp0"],
        ini["FrictionTorqueMod\\NoAssists1\\TurnClamp1"],
        ini["FrictionTorqueMod\\NoAssists0\\StraightenClamp0"],
        ini["FrictionTorqueMod\\NoAssists0\\StraightenClamp1"],
        ini["FrictionTorqueMod\\NoAssists1\\StraightenClamp0"],
        ini["FrictionTorqueMod\\NoAssists1\\StraightenClamp1"],
        ini["FullThrottleShiftDownSafetyScale"],
        ini["HighSpeedDragSpeed0MetersSec"],
        ini["HighSpeedDragSpeed1MetersSec"],
        ini["HighSpeedDragScale0"],
        ini["HighSpeedDragScale1"],
        surf["HardWorldFriction"],
        surf["HardWorldElasticity"],
        ini["CarObjWorldCollTorqueScaleYaw"],
        surf["Grass.FrictionScale"],
        surf["Grass.OffRoadDryPeakSA"],
    ]


def build_stock_torque_curve(
    cur: sqlite3.Cursor, car: sqlite3.Row
) -> tuple[float, float, float, float, float, float, list[float]]:
    """Return (redline_rpm, stall_rpm, start_rpm, curve_max_rpm, torque_scale_nm, zero_throttle_nm, norm64)."""
    cid = car["Id"]
    eng_u = cur.execute("SELECT EngineID FROM List_UpgradeEngine WHERE Ordinal=? AND IsStock=1", (cid,)).fetchone()
    mot_u = cur.execute("SELECT MotorID FROM List_UpgradeMotor WHERE Ordinal=? AND IsStock=1", (cid,)).fetchone()

    redline = car["SimRedlineAngVel"] * 60.0 / math.tau
    stall = 800.0
    start_rpm = redline * 0.55
    zero_thr_nm = 0.0

    ice_pts: list[tuple[float, float]] | None = None
    ice_usable_max = 0.0
    if eng_u is not None:
        eid = eng_u["EngineID"]
        cam = cur.execute(
            "SELECT * FROM List_UpgradeEngineCamshaft WHERE EngineID=? AND IsStock=1", (eid,)
        ).fetchone()
        tc = cur.execute(
            "SELECT * FROM List_TorqueCurve WHERE TorqueCurveID=?", (cam["TorqueCurveFullThrottleID"],)
        ).fetchone()
        n = int(tc["NumTorqueValues"])
        cmax = float(cam["TorqueCurveMaxRPM"])
        redline = float(cam["RedlineRPM"])
        stall = float(cam["StallRPM"])
        start_rpm = float(cam["StartRPM"]) if cam["StartRPM"] else redline * 0.55
        zero_thr_nm = float(tc["ZeroThrottleTorqueScale"])

        rp = cur.execute(
            "SELECT TorqueScale FROM List_UpgradeEngineRestrictorPlate WHERE EngineID=? AND IsStock=1", (eid,)
        ).fetchone()
        rp_scale = float(rp["TorqueScale"]) if rp else 1.0

        fi = None
        fi_kind = ""
        for tbl in FI_TABLES:
            row = cur.execute(f"SELECT * FROM {tbl} WHERE EngineID=? AND IsStock=1", (eid,)).fetchone()
            if row is not None:
                fi = row
                fi_kind = tbl
                break

        step = cmax / max(1, n - 1)
        # Drop the final hard-cutoff sentinel (typically -2.63 at cmax) so interpolation up to cutoff is smooth
        usable_n = n - 1 if n >= 3 and tc[f"v{n - 1}"] < 0 else n
        ice_usable_max = (usable_n - 1) * step
        ice_pts = []
        for i in range(usable_n):
            rpm = i * step
            base = float(tc[f"v{i}"]) * float(tc["TorqueScale"]) * rp_scale
            if fi is not None and base > 0:
                if fi_kind in ("List_UpgradeEngineDSC", "List_UpgradeEngineCSC"):
                    frac = max(0.0, min(1.0, rpm / max(1.0, redline)))
                    sc = (
                        float(fi["ZeroRPMScale"])
                        + (float(fi["RedlineRPMScale"]) - float(fi["ZeroRPMScale"])) * frac
                        - (1.0 - float(fi["RobScale"]))
                    )
                else:
                    sc = float(fi["MaxScale"]) - (1.0 - float(fi["RobScale"]))
                rpm0 = float(fi["TorqueDropOffRPM0"])
                rpm1 = float(fi["TorqueDropOffRPM1"])
                if rpm > rpm0:
                    dt_f = max(0.0, min(1.0, (rpm - rpm0) / max(1.0, rpm1 - rpm0)))
                    sc *= float(fi["TorqueDropOffScale0"]) + (
                        float(fi["TorqueDropOffScale1"]) - float(fi["TorqueDropOffScale0"])
                    ) * dt_f
                base *= sc
            ice_pts.append((rpm, base))

    mot_pts: list[tuple[float, float]] | None = None
    mot_usable_max = 0.0
    if mot_u is not None:
        mot = cur.execute("SELECT * FROM Data_Motor WHERE MotorID=?", (mot_u["MotorID"],)).fetchone()
        tc = cur.execute(
            "SELECT * FROM List_TorqueCurve WHERE TorqueCurveID=?", (mot["TorqueCurveFullThrottleID"],)
        ).fetchone()
        n = int(tc["NumTorqueValues"])
        usable_n = n - 1 if n >= 3 and tc[f"v{n - 1}"] < 0 else n
        mot_usable_max = (usable_n - 1) * 100.0
        if eng_u is None:
            redline = float(mot["RedlineRPM"])
            stall = 0.0
            start_rpm = 0.0
            zero_thr_nm = float(tc["ZeroThrottleTorqueScale"])
        mot_pts = [(i * 100.0, float(tc[f"v{i}"]) * float(tc["TorqueScale"])) for i in range(usable_n)]

    curve_max_rpm = max(ice_usable_max, mot_usable_max, redline)

    def sample(pts: list[tuple[float, float]] | None, rpm: float) -> float:
        if not pts:
            return 0.0
        if rpm <= pts[0][0]:
            return pts[0][1]
        if rpm >= pts[-1][0]:
            return pts[-1][1]
        step_local = (pts[-1][0] - pts[0][0]) / max(1, len(pts) - 1)
        idx = (rpm - pts[0][0]) / max(1e-6, step_local)
        i0 = int(idx)
        i1 = min(len(pts) - 1, i0 + 1)
        f = idx - i0
        return pts[i0][1] * (1.0 - f) + pts[i1][1] * f

    raw64 = [
        sample(ice_pts, curve_max_rpm * k / (TORQUE_SAMPLES - 1))
        + sample(mot_pts, curve_max_rpm * k / (TORQUE_SAMPLES - 1))
        for k in range(TORQUE_SAMPLES)
    ]
    peak_nm = max(max(raw64), 1.0)
    norm64 = [max(-1.9, min(1.9, v / peak_nm)) for v in raw64]
    return redline, stall, start_rpm, curve_max_rpm, peak_nm, zero_thr_nm, norm64


def resolve_catalog_map(
    catalog_cars: list[dict], media_to_idx: dict[str, int], map_path: Path
) -> list[int]:
    """Resolve authoritative catalog_id -> FM4 MediaName manifest with strict validation."""
    raw_manifest = json.loads(map_path.read_text(encoding="utf-8"))
    if not isinstance(raw_manifest, dict):
        raise ValueError(f"Catalog map {map_path} must be a JSON object")

    id_to_media: dict[str, str] = {}
    for media, cat_ids in raw_manifest.items():
        if media not in media_to_idx:
            raise ValueError(f"Catalog map references unknown FM4 MediaName '{media}'")
        if not isinstance(cat_ids, list):
            raise ValueError(f"Catalog map entry for '{media}' must be a list of catalog IDs")
        for cid in cat_ids:
            if cid in id_to_media:
                raise ValueError(f"Duplicate catalog ID '{cid}' in {map_path}")
            id_to_media[cid] = media

    seen_catalog: set[str] = set()
    out: list[int] = []
    for car in catalog_cars:
        cid = car["id"]
        if cid in seen_catalog:
            raise ValueError(f"Duplicate catalog ID '{cid}' in catalog.json")
        seen_catalog.add(cid)
        if cid not in id_to_media:
            raise ValueError(f"Catalog ID '{cid}' is missing from {map_path}")
        out.append(media_to_idx[id_to_media[cid]])

    extra = set(id_to_media) - seen_catalog
    if extra:
        sample = sorted(extra)[:5]
        raise ValueError(f"{map_path} has {len(extra)} catalog IDs absent from catalog.json: {sample}")
    return out


def build_binary(
    fm4_media: Path,
    catalog_path: Path = CATALOG_PATH,
    map_path: Path = DEFAULT_MAP_PATH,
) -> bytes:
    db_path = fm4_media / "db/gamedb.slt"
    ini_path = fm4_media / "physics/PhysicsSettings.ini"
    surf_path = fm4_media / "physics/surfaceTypes.xml"
    for p in (db_path, ini_path, surf_path, catalog_path, map_path):
        if not p.is_file():
            raise FileNotFoundError(f"Required source file missing: {p}")

    ini = parse_physics_settings(ini_path)
    surf = parse_surface_types(surf_path)
    globals_list = extract_globals(ini, surf)
    assert len(globals_list) == 50

    con = sqlite3.connect(f"file:{db_path}?mode=ro", uri=True)
    con.row_factory = sqlite3.Row
    cur = con.cursor()

    curve_rows = cur.execute("SELECT * FROM List_TireFrictionCurve ORDER BY FrictionCurveID").fetchall()
    curve_id_to_idx = {int(r["FrictionCurveID"]): i for i, r in enumerate(curve_rows)}

    multi_by_id = {
        int(r["FrictionMultiCurveID"]): r
        for r in cur.execute("SELECT * FROM List_TireFrictionMultiCurve").fetchall()
    }
    affect_by_id = {
        int(r["AffectCurveID"]): r for r in cur.execute("SELECT * FROM List_TireAffectCurve").fetchall()
    }
    comp_rows = cur.execute("SELECT * FROM List_TireCompound ORDER BY TireCompoundID").fetchall()
    comp_id_to_idx = {int(r["TireCompoundID"]): i for i, r in enumerate(comp_rows)}

    tire_mods = {
        int(r["Ordinal"]): (float(r["FrontFrictionScale"]), float(r["RearFrictionScale"]))
        for r in cur.execute("SELECT Ordinal, FrontFrictionScale, RearFrictionScale FROM TireMod_FrictionScale").fetchall()
    }

    car_rows = cur.execute("SELECT * FROM Data_Car ORDER BY Id").fetchall()
    vehicles: list[dict] = []
    for car in car_rows:
        cid = int(car["Id"])
        media = str(car["MediaName"])
        drive = {1: 1, 2: 0, 3: 2}[int(car["DriveTypeID"])]  # 0=RWD, 1=FWD, 2=AWD

        tc_u = cur.execute(
            "SELECT TireCompoundID FROM List_UpgradeTireCompound WHERE Ordinal=? AND IsStock=1", (cid,)
        ).fetchone()
        comp_idx = comp_id_to_idx[int(tc_u["TireCompoundID"])]

        body_u = cur.execute(
            "SELECT CarBodyID FROM List_UpgradeCarBody WHERE Ordinal=? AND IsStock=1", (cid,)
        ).fetchone()
        body = cur.execute("SELECT * FROM Data_CarBody WHERE Id=?", (body_u["CarBodyID"],)).fetchone()
        wb = float(body["ModelWheelbase"])
        w_f = float(car["FrontTireWidthMM"])
        w_r = float(car["RearTireWidthMM"])
        # ModelFrontTrackOuter / ModelRearTrackOuter are outer-edge-to-outer-edge; subtract tire width for contact-center track
        tf = max(0.8, float(body["ModelFrontTrackOuter"]) - w_f * 0.001)
        tr = max(0.8, float(body["ModelRearTrackOuter"]) - w_r * 0.001)
        bbox_h = float(body["PristineBoundingBoxMaxY"]) - float(body["PristineBoundingBoxMinY"])
        ride_h = 0.5 * (float(car["FrontStockRideHeight"]) + float(car["RearStockRideHeight"]))
        # Geometric CG-height heuristic (gamedb.slt omits CG height): ride height + 0.27 * body bbox height
        cg_h = max(0.32, min(0.95, ride_h + bbox_h * 0.27))

        sw_f = w_f * (float(car["FrontTireAspect"]) / 100.0) * 0.001
        sw_r = w_r * (float(car["RearTireAspect"]) / 100.0) * 0.001
        r_f = float(car["FrontWheelDiameterIN"]) * 0.0127 + sw_f
        r_r = float(car["RearWheelDiameterIN"]) * 0.0127 + sw_r
        fric_f, fric_r = tire_mods.get(cid, (1.0, 1.0))

        # Stock aero: Data_Car body aero + stock RearWing + stock FrontBumper (lbf @ 100 mph, including LateralDrag)
        wing_df = wing_drag = wing_lat_drag = 0.0
        w_row = cur.execute(
            """SELECT a.DefaultTuneSlider, a.Drag0, a.Drag1, a.Downforce0, a.Downforce1, a.LateralDrag
               FROM List_UpgradeRearWing u JOIN List_AeroPhysics a ON u.AeroPhysicsID = a.AeroPhysicsID
               WHERE u.Ordinal=? AND u.IsStock=1""",
            (cid,),
        ).fetchone()
        if w_row is not None:
            s = float(w_row["DefaultTuneSlider"])
            wing_drag = float(w_row["Drag0"]) + (float(w_row["Drag1"]) - float(w_row["Drag0"])) * s
            wing_df = float(w_row["Downforce0"]) + (float(w_row["Downforce1"]) - float(w_row["Downforce0"])) * s
            wing_lat_drag = float(w_row["LateralDrag"])

        bump_df = bump_drag = bump_lat_drag = 0.0
        b_row = cur.execute(
            """SELECT a.DefaultTuneSlider, a.Drag0, a.Drag1, a.Downforce0, a.Downforce1, a.LateralDrag
               FROM List_UpgradeCarBodyFrontBumper u JOIN List_AeroPhysics a ON u.AeroPhysicsID = a.AeroPhysicsID
               WHERE u.CarBodyID=? AND u.IsStock=1""",
            (body_u["CarBodyID"],),
        ).fetchone()
        if b_row is not None:
            s = float(b_row["DefaultTuneSlider"])
            bump_drag = float(b_row["Drag0"]) + (float(b_row["Drag1"]) - float(b_row["Drag0"])) * s
            bump_df = float(b_row["Downforce0"]) + (float(b_row["Downforce1"]) - float(b_row["Downforce0"])) * s
            bump_lat_drag = float(b_row["LateralDrag"])

        aero_drag = (float(car["BodyAeroLongitudinalDrag"]) + wing_drag + bump_drag) * float(car["GameDragScale"])
        df_front = float(car["BodyAeroForwardDownforceFront"]) + bump_df
        df_rear = float(car["BodyAeroForwardDownforceRear"]) + wing_df
        lat_drag_f = float(car["BodyAeroLateralDragFront"]) + bump_lat_drag
        lat_drag_r = float(car["BodyAeroLateralDragRear"]) + wing_lat_drag

        # Drivetrain: transmission, clutch, differential (front/center/rear), driveline inertia
        dt_id = int(
            cur.execute("SELECT DrivetrainID FROM List_UpgradeDrivetrain WHERE Ordinal=? AND IsStock=1", (cid,))
            .fetchone()["DrivetrainID"]
        )
        trans = cur.execute(
            "SELECT * FROM List_UpgradeDrivetrainTransmission WHERE DrivetrainID=? AND IsStock=1", (dt_id,)
        ).fetchone()
        clutch = cur.execute(
            "SELECT * FROM List_UpgradeDrivetrainClutch WHERE DrivetrainID=? AND IsStock=1", (dt_id,)
        ).fetchone()
        diff = cur.execute(
            "SELECT * FROM List_UpgradeDrivetrainDifferential WHERE DrivetrainID=? AND IsStock=1", (dt_id,)
        ).fetchone()
        driveline = cur.execute(
            "SELECT MomentInertia FROM List_UpgradeDrivetrainDriveline WHERE DrivetrainID=? AND IsStock=1", (dt_id,)
        ).fetchone()

        gears = [max(0.0, float(trans[f"GearRatio{k}"])) for k in range(1, 9)]
        n_gears = max(1, min(8, sum(1 for g in gears if g > 0.05)))

        # Engine, flywheel, hybrid motor, driveline & transmission rotating inertia
        eng_u = cur.execute("SELECT EngineID FROM List_UpgradeEngine WHERE Ordinal=? AND IsStock=1", (cid,)).fetchone()
        mot_u = cur.execute("SELECT MotorID FROM List_UpgradeMotor WHERE Ordinal=? AND IsStock=1", (cid,)).fetchone()
        eng_i = 0.0
        if eng_u is not None:
            e_row = cur.execute("SELECT MomentInertia FROM Data_Engine WHERE EngineID=?", (eng_u["EngineID"],)).fetchone()
            fw_row = cur.execute(
                "SELECT MomentInertia FROM List_UpgradeEngineFlywheel WHERE EngineID=? AND IsStock=1",
                (eng_u["EngineID"],),
            ).fetchone()
            eng_i += float(e_row["MomentInertia"]) + (float(fw_row["MomentInertia"]) if fw_row else 0.0)
        if mot_u is not None:
            m_row = cur.execute("SELECT MomentInertia FROM Data_Motor WHERE MotorID=?", (mot_u["MotorID"],)).fetchone()
            eng_i += float(m_row["MomentInertia"])
        eng_i += float(trans["MomentInertia"]) + (float(driveline["MomentInertia"]) if driveline else 0.0)
        if eng_i <= 0.0:
            eng_i = 0.15

        redline, stall, start_rpm, curve_max_rpm, tq_scale_nm, zero_thr_nm, tq64 = build_stock_torque_curve(cur, car)

        brk = cur.execute("SELECT * FROM List_UpgradeBrakes WHERE Ordinal=? AND IsStock=1", (cid,)).fetchone()
        sd_u = cur.execute("SELECT * FROM List_UpgradeSpringDamper WHERE Ordinal=? AND IsStock=1", (cid,)).fetchone()
        sf = cur.execute(
            "SELECT * FROM List_SpringDamperPhysics WHERE SpringDamperPhysicsID=?",
            (sd_u["FrontSpringDamperPhysicsID"],),
        ).fetchone()
        sr = cur.execute(
            "SELECT * FROM List_SpringDamperPhysics WHERE SpringDamperPhysicsID=?",
            (sd_u["RearSpringDamperPhysicsID"],),
        ).fetchone()
        sw_f_row = cur.execute(
            """SELECT a.DefSwaybarStiffness FROM List_UpgradeAntiSwayFront u
               JOIN List_AntiSwayPhysics a ON u.AntiSwayPhysicsID=a.AntiSwayPhysicsID
               WHERE u.Ordinal=? AND u.IsStock=1""",
            (cid,),
        ).fetchone()
        sw_r_row = cur.execute(
            """SELECT a.DefSwaybarStiffness FROM List_UpgradeAntiSwayRear u
               JOIN List_AntiSwayPhysics a ON u.AntiSwayPhysicsID=a.AntiSwayPhysicsID
               WHERE u.Ordinal=? AND u.IsStock=1""",
            (cid,),
        ).fetchone()

        awd_split = float(diff["RearToqueSplit"]) if drive == 2 else (0.0 if drive == 1 else 1.0)

        floats = [
            float(car["CurbWeight"]) * 100.0,
            float(car["WeightDistribution"]),
            wb,
            tf,
            tr,
            cg_h,
            r_f,
            r_r,
            w_f,
            w_r,
            sw_f,
            sw_r,
            fric_f,
            fric_r,
            float(sf["StaticCamber"]),
            float(sr["StaticCamber"]),
            aero_drag,
            df_front,
            df_rear,
            lat_drag_f,
            lat_drag_r,
            float(car["SteerMaxAngle"]),
            float(car["SteerMaxAngleFiltered"]),
            float(car["SteerMaxAngVelTurning"]),
            float(car["SteerAngVelCountersteer"]),
            float(car["SteerSpeedSensitiveMaxGees"]),
            float(trans["FinalDriveRatio"]),
            float(trans["GearShiftTime"]),
            float(clutch["ClutchInTime"]) if clutch else 0.05,
            float(clutch["ClutchOutTime"]) if clutch else 0.10,
            float(trans["GearRatio0"]),
            *gears,
            redline,
            stall,
            start_rpm,
            curve_max_rpm,
            tq_scale_nm,
            float(car["GameTorqueScale"]),
            zero_thr_nm,
            eng_i,
            float(brk["FrontBrakeSize"]),
            float(brk["RearBrakeSize"]),
            float(brk["FrontCaliperPistons"]),
            float(brk["RearCaliperPistons"]),
            float(brk["GameFrictionScaleBraking"]),
            float(brk["BrakeBiasSlider"]),
            float(brk["BiasHandbrake"]),
            float(brk["ReleasePointABS"]),
            float(brk["DurationABS"]),
            float(brk["ReleasePointABSFrontNoSteer"]),
            float(brk["ReleasePointABSFrontFullSteer"]),
            float(brk["ReleasePointABSRearNoSteer"]),
            float(brk["ReleasePointABSRearFullSteer"]),
            float(sf["DefSpringRate"]),
            float(sr["DefSpringRate"]),
            float(sf["DefDampenBumpRate"]),
            float(sr["DefDampenBumpRate"]),
            float(sf["DefDampenReboundRate"]),
            float(sr["DefDampenReboundRate"]),
            float(sw_f_row["DefSwaybarStiffness"]),
            float(sw_r_row["DefSwaybarStiffness"]),
            float(diff["FrontLimitedSlipTorqueAccel"]),
            float(diff["RearLimitedSlipTorqueAccel"]),
            float(diff["RearLimitedSlipTorqueDecel"]),
            float(diff["CenterLimitedSlipTorqueAccel"]),
            float(diff["CenterLimitedSlipTorqueDecel"]),
            float(diff["RearLimitedSlipRelVelClamp"]),
            awd_split,
            float(car["SimTopSpeed"]),
            float(car["SimTimeTo60MPH"]),
            float(car["SimTimeTo100MPH"]),
            float(car["SimTimeQuarterMile"]),
            float(car["SimSpeedQuarterMile"]),
            float(car["SimBrakeDistance60MPH"]),
            float(car["SimBrakeDistance100MPH"]),
            float(car["SimLatGees60MPH"]),
            float(car["SimLatGees120MPH"]),
            float(car["SimPeakPower"]) / 10.0,
            float(car["SimPeakTorque"]) * 100.0,
            float(car["PerformanceIndex"]),
        ]
        assert len(floats) == 87, f"Expected 87 floats, got {len(floats)}"
        vehicles.append(
            {
                "media": media,
                "id": cid,
                "year": int(car["Year"]),
                "class_id": int(car["ClassID"]),
                "drive": drive,
                "n_gears": n_gears,
                "comp_idx": comp_idx,
                "floats": floats,
                "tq64": tq64,
            }
        )

    con.close()

    media_to_idx = {v["media"]: i for i, v in enumerate(vehicles)}
    catalog_cars = json.loads(catalog_path.read_text(encoding="utf-8"))["cars"]
    cat_map = resolve_catalog_map(catalog_cars, media_to_idx, map_path)

    buf = bytearray()
    buf += struct.pack("<4s5I", MAGIC, VERSION, len(comp_rows), len(curve_rows), len(vehicles), len(cat_map))
    buf += struct.pack(f"<{len(globals_list)}f", *globals_list)

    for r in curve_rows:
        buf += struct.pack("<f", float(r["FrictionScale"]))
        samples = [max(0, min(65535, round(float(r[f"v{k}"]) * 32768.0))) for k in range(100)]
        buf += struct.pack("<100H", *samples)

    for c in comp_rows:
        mlat = multi_by_id[int(c["FrictionMultiCurveLateralID"])]
        mlon = multi_by_id[int(c["FrictionMultiCurveLongitudinalID"])]
        spd_c = affect_by_id[int(c["AffectCurveSpeedAffectFrictionID"])]
        cam_lat = affect_by_id[int(c["AffectCurveCamberAffectLatFrictionID"])]
        cam_lon = affect_by_id[int(c["AffectCurveCamberAffectLongFrictionID"])]
        lat0 = curve_id_to_idx[int(mlat["TireFrictionCurveID0"])]
        lat1 = curve_id_to_idx[int(mlat["TireFrictionCurveID1"])]
        lon0 = curve_id_to_idx[int(mlon["TireFrictionCurveID0"])]
        lon1 = curve_id_to_idx[int(mlon["TireFrictionCurveID1"])]
        buf += struct.pack(
            "<10f4H6f",
            float(c["TorqueFreeLatFrictionScale"]),
            float(c["TorqueFreeLongFrictionScaleBrake"]),
            float(c["TorqueFreeLongFrictionScaleAccel0"]),
            float(c["TorqueFreeLongFrictionScaleAccel1"]),
            float(c["TorqueFreeLongFrictionScaleAccelSpeed0"]),
            float(c["TorqueFreeLongFrictionScaleAccelSpeed1"]),
            float(c["MomentInertia"]),
            float(c["TireFricWidth0"]),
            float(c["TireFricWidth1"]),
            float(c["TireFricScale0"]),
            lat0,
            lat1,
            lon0,
            lon1,
            float(c["TireFricScale1"]),
            float(mlat["MaxSlip"]),
            float(mlon["MaxSlip"]),
            float(mlat["MinLoadCurve"]),
            float(mlat["MaxLoadCurve"]),
            float(mlat["LoadClamp"]),
        )
        cam_lat_vals = [float(cam_lat[f"v{k}"]) * float(cam_lat["OutputScale"]) for k in range(CAMBER_SAMPLES)]
        cam_lon_vals = [float(cam_lon[f"v{k}"]) * float(cam_lon["OutputScale"]) for k in range(CAMBER_SAMPLES)]
        spd_vals = [float(spd_c[f"v{k}"]) * float(spd_c["OutputScale"]) for k in range(SPEED_SAMPLES)]
        buf += struct.pack(
            f"<{CAMBER_SAMPLES}f{CAMBER_SAMPLES}f2f{SPEED_SAMPLES}f",
            *cam_lat_vals,
            *cam_lon_vals,
            float(spd_c["MinInput"]),
            float(spd_c["MaxInput"]),
            *spd_vals,
        )

    for v in vehicles:
        mbytes = v["media"].encode("ascii")
        buf += struct.pack("<B", len(mbytes)) + mbytes
        buf += struct.pack(
            "<HHBBBB",
            v["id"],
            v["year"],
            v["class_id"],
            v["drive"],
            v["n_gears"],
            v["comp_idx"],
        )
        buf += struct.pack("<87f", *v["floats"])
        tq_i16 = [max(-32768, min(32767, round(x * 16384.0))) for x in v["tq64"]]
        buf += struct.pack(f"<{TORQUE_SAMPLES}h", *tq_i16)

    buf += struct.pack(f"<{len(cat_map)}H", *cat_map)
    return bytes(buf)


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--fm4-media", type=Path, default=DEFAULT_FM4_MEDIA, help="Path to extracted FM4 Disc 1 Media/")
    parser.add_argument("--catalog", type=Path, default=CATALOG_PATH, help="Path to catalog.json")
    parser.add_argument("--map", type=Path, default=DEFAULT_MAP_PATH, help="Path to forza4_catalog_map.json")
    parser.add_argument("--out", type=Path, default=DEFAULT_OUT, help="Output forza4_physics.bin path")
    parser.add_argument("--check", action="store_true", help="Verify committed binary matches independent extraction")
    args = parser.parse_args()

    payload = build_binary(args.fm4_media, catalog_path=args.catalog, map_path=args.map)
    if args.check:
        if not args.out.is_file():
            print(f"MISSING {args.out}", file=sys.stderr)
            return 1
        if args.out.read_bytes() != payload:
            print(f"MISMATCH {args.out} differs from extractor output ({len(payload)} bytes)", file=sys.stderr)
            return 1
        print(f"OK {args.out} ({len(payload)} bytes) matches current extractor output from FM4 ISO inputs")
        return 0

    args.out.write_bytes(payload)
    print(f"Wrote {args.out} ({len(payload)} bytes)")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
