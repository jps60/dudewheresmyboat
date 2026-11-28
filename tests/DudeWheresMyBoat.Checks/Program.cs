using DudeWheresMyBoat;

void Check(bool condition, string description) { if (!condition) throw new Exception(description); }
Check(Palette.TryHex("#aB03fF", out var rgb) && rgb.R == 171 && rgb.G == 3 && rgb.B == 255 && rgb.A == 255, "RGB is case insensitive and opaque");
Check(Palette.TryHex(" #12345680 ", out var rgba) && rgba.R == 18 && rgba.G == 52 && rgba.B == 86 && rgba.A == 128, "RGBA and whitespace");
Check(Palette.TryHex("#00000000", out var zero) && zero.A == 0, "Transparent black");
foreach (string? invalid in new[] { null, "", "white", "123456", "#fff", "#1234567", "#GGGGGG", "#-00000", "#123456789", "#12 456" })
    Check(!Palette.TryHex(invalid, out _), "Reject invalid hex: " + invalid);
var colors = new HashSet<string>();
foreach (var preset in Enum.GetValues<ColorPreset>().Where(p => p != ColorPreset.Custom)) {
    var c = Palette.Resolve(preset, "bad input ignored", out bool valid);
    Check(valid && c.A == 255, "Preset is valid and opaque");
    Check(colors.Add($"{c.R},{c.G},{c.B}"), "Preset colors are distinct");
}
var fallback = Palette.Resolve(ColorPreset.Custom, "bad", out bool ok);
Check(!ok && fallback.R == 255 && fallback.G == 255 && fallback.B == 255 && fallback.A == 255, "Invalid custom falls back to white");
Console.WriteLine("PASS: hex parsing, alpha, invalid values, presets and fallback.");
