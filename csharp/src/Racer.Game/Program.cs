using Racer.Game.Platform;

// racer --icon out.png                           the app icon
// racer --shots <dir> [--size WxH] [--dpr N] [--scene menus|garage|bench|dealer|race] [--pad]   headless, silent screenshots of the real screens
// racer --parts out.png --cars a,b,c [--mod ID] [--option N] [--look id=n,..] [--angle A]   headless contact sheet of customization
// racer --car3d out.png --car ID [--look id=n,..] [--steer RAD] [--spin RAD] [--angle RAD] [--dist MULT] [--size WxH]   headless 3D road-renderer car capture
// racer --playtest <dir> --car ID [--assist full|light|off] [--no-media] [--no-video]   play one car and write its telemetry and pictures (use tools/playtest.py)
// racer --playtest <dir> --car ID --strip shakedown|street --from S --to S [--fps N]   replay part of that drive as pictures
// racer --playtest - --car ID --pace             time 180 real frames of that drive
// racer --world <dir> [--at downtown;x,y,heading] [--car ID] [--seed N] [--size WxH] [--frames N]   headless pictures of the city, with a random car
// racer                                         the game
var a = args.ToList();
string? Opt(string name) { int i = a.IndexOf(name); return i >= 0 && i + 1 < a.Count ? a[i + 1] : null; }
if (a.Contains("--icon")) return Icon.Write(Opt("--icon")!);
if (a.Contains("--car3d"))
{
    var size = (Opt("--size") ?? "960x540").Split('x');
    return Car3DShot.Run(Opt("--car3d")!, Opt("--car")!, Opt("--look"), double.Parse(Opt("--steer") ?? "0"),
        double.Parse(Opt("--spin") ?? "0"), double.Parse(Opt("--angle") ?? "0.62"),
        double.Parse(Opt("--dist") ?? "1.0"), int.Parse(size[0]), int.Parse(size[1]));
}
if (a.Contains("--world"))
{
    var size = (Opt("--size") ?? "1600x900").Split('x');
    return WorldShot.Run(Opt("--world")!, Opt("--at"), Opt("--car"), Opt("--seed") is { } seed ? int.Parse(seed) : null, int.Parse(size[0]), int.Parse(size[1]), int.Parse(Opt("--frames") ?? "24"));
}
if (a.Contains("--playtest"))
{
    if (!Enum.TryParse(Opt("--assist") ?? "light", true, out Racer.Core.SteerAssist assist)) { Console.Error.WriteLine("--assist is full, light or off"); return 2; }
    if (a.Contains("--pace")) return Racer.Game.Platform.Playtest.PlaytestRun.Pace(Opt("--car")!);
    if (Opt("--strip") is { } scenario)
        return Racer.Game.Platform.Playtest.PlaytestRun.Strip(Opt("--playtest")!, Opt("--car")!, scenario, double.Parse(Opt("--from") ?? "0"),
            double.Parse(Opt("--to") ?? "1"), double.Parse(Opt("--fps") ?? "10"), assist);
    return Racer.Game.Platform.Playtest.PlaytestRun.Run(Opt("--playtest")!, Opt("--car")!, assist, !a.Contains("--no-media"), !a.Contains("--no-video"));
}
if (a.Contains("--view"))
{
    var size = (Opt("--size") ?? "1400x1000").Split('x');
    return AuditSheet.View(Opt("--view")!, Opt("--car")!, Opt("--look") ?? "", double.Parse(Opt("--angle") ?? "0.62"),
        double.Parse(Opt("--elev") ?? "0.24"), int.Parse(size[0]), int.Parse(size[1]));
}
if (a.Contains("--tile"))
{
    var size = (Opt("--size") ?? "1100x1100").Split('x');
    return AuditSheet.ViewTile(Opt("--tile")!, Opt("--car")!, int.Parse(Opt("--sheet") ?? "1"), int.Parse(Opt("--idx") ?? "2"),
        int.Parse(size[0]), int.Parse(size[1]));
}
if (a.Contains("--attachments") || a.Contains("--wheel-audit"))
{
    var ids = Opt("--cars")?.Split(',') ?? Racer.Core.Catalog.Cars
        .Where(car => Racer.Core.CarFit.For(car.Id) is { IsBike: false }).Select(car => car.Id).ToArray();
    return a.Contains("--wheel-audit") ? AttachmentAudit.Wheels(ids) : AttachmentAudit.Run(ids);
}
if (a.Contains("--audit"))
{
    var cars = Opt("--cars")!.Split(',');
    if (Opt("--cat") is { } cat)
        return AuditSheet.RunCategory(Opt("--audit")!, cars, cat, int.Parse(Opt("--cell") ?? "360"), int.Parse(Opt("--cols") ?? "6"));
    return AuditSheet.Run(Opt("--audit")!, cars, int.Parse(Opt("--cell") ?? "700"), a.Contains("--stock"), a.Contains("--measure"));
}
if (a.Contains("--parts"))
    return PartsSheet.Run(Opt("--parts")!, Opt("--cars")!.Split(','), Opt("--mod"), double.Parse(Opt("--angle") ?? "2.62"), int.Parse(Opt("--cell") ?? "320"), int.Parse(Opt("--option") ?? "-1"), Opt("--look"));
if (a.Contains("--shots"))
{
    var size = (Opt("--size") ?? "1440x900").Split('x');
    return Shots.Run(Opt("--shots")!, float.Parse(size[0]), float.Parse(size[1]), float.Parse(Opt("--dpr") ?? "2"), Opt("--scene"), a.Contains("--pad"));
}
// RACER_MUTE=1 or --mute never opens an audio device; --frames N and --capture file.png let a run with SDL's dummy drivers prove the loop
bool muted = a.Contains("--mute") || Environment.GetEnvironmentVariable("RACER_MUTE") == "1";
int frames = int.Parse(Opt("--frames") ?? "0");
float? rd = Opt("--render-dpr") is { } r ? float.Parse(r) : null;
return Window.Run(frames, Opt("--capture"), muted, rd);
