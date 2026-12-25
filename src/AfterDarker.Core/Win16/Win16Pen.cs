namespace AfterDarker.Core.Win16;

/// <summary>A guest pen's solid color and device-pixel width under our identity mapping.</summary>
/// <param name="Color">Direct RGB or a PALETTEINDEX resolved at paint time.</param>
/// <param name="Width">One through three pixels; CreatePen width zero is normalized to one.</param>
internal sealed record Win16Pen(uint Color, int Width);
