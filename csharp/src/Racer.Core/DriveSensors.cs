namespace Racer.Core;

/// <summary>Optional taps on the final solver substep. No instrumentation buffers in normal play.</summary>
public sealed class DriveSensors
{
    public readonly WheelReading[] Wheels = new WheelReading[4];
    public PowerReading Power;
    public ContactReading? Contact;
    public ChassisReading Chassis;
    public bool Recovered;
}

public readonly record struct WheelReading(
    double LoadN, double SlipRatio, double SlipDeg, double NormalizedSlip,
    double LongN, double LateralN, double DriveNm, double BrakeNm, double Rpm, double AbsMs,
    double RoadMps, double SideMps, double TreadMps, double PeakRatio, double PeakAngleDeg, double AbsThreshold, double TravelMm = 0, double RoadStepMm = 0);

public readonly record struct PowerReading(
    double Throttle, double Brake, double Handbrake, double TargetSteerDeg, double SteerLimitDeg,
    double ClutchCoupling, bool Reverse, double AxleNm, double CutRpm, double TractionCut,
    double SlideCorrectionRad, double FrontDownforceN, double RearDownforceN,
    double RevScale, double GovernorScale, double SlideScale, double RecoveryScale, double Ratio, double RequestedNm,
    double ShiftEngagement, double TorqueScale);

public readonly record struct ContactReading(
    double NormalMps, double EastM, double SouthM, double NormalEast, double NormalSouth, int BodyCircle, int ModelIndex);

public readonly record struct ChassisReading(
    double GripMultiplier, double DragN, double RollingN, double ForceForwardN, double ForceRightN,
    double YawMomentNm, double YawAccelRadS2, double FrontTransferN, double LeftTransferN, double BrakeBiasFront);
