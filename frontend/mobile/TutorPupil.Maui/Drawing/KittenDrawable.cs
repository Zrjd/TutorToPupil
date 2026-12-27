using Microsoft.Maui.Graphics;
using TutorPupil.Client.Services;

namespace TutorPupil.Maui.Drawing;

/// <summary>Рисует плюшевого котёнка в трёх настроениях для MAUI-виджета заданий.</summary>
public sealed class KittenDrawable : IDrawable
{
    private static readonly Color FurLight = Color.FromArgb("#FFE2BD");
    private static readonly Color FurHighlight = Color.FromArgb("#FFF8EC");
    private static readonly Color FurEar = Color.FromArgb("#FFD4AC");
    private static readonly Color EarPink = Color.FromArgb("#FFB1C1");
    private static readonly Color CheekPink = Color.FromArgb("#FFA9BC");
    private static readonly Color NosePink = Color.FromArgb("#F08FA5");
    private static readonly Color MouthPink = Color.FromArgb("#C98692");
    private static readonly Color EyeBrown = Color.FromArgb("#6B4636");
    private static readonly Color Whisker = Color.FromArgb("#D9A584");
    private static readonly Color BubblePink = Color.FromArgb("#FF9FB2");
    private static readonly Color StarGold = Color.FromArgb("#FFBF73");

    public AssignmentKittenMood Mood { get; set; } = AssignmentKittenMood.Sleeping;

    public float Phase { get; set; }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        if (dirtyRect.Width <= 0 || dirtyRect.Height <= 0)
        {
            return;
        }

        canvas.SaveState();
        canvas.Antialias = true;

        var scale = Math.Min(dirtyRect.Width / 118f, dirtyRect.Height / 96f);
        var offsetX = (dirtyRect.Width - 118f * scale) / 2f;
        var offsetY = (dirtyRect.Height - 96f * scale) / 2f;
        canvas.Translate(offsetX, offsetY);
        canvas.Scale(scale, scale);

        if (Mood == AssignmentKittenMood.Sleeping)
        {
            var breathe = MathF.Sin(Phase * 0.55f) * 1.3f;
            canvas.Translate(0, breathe);
        }
        else if (Mood == AssignmentKittenMood.Thoughtful)
        {
            var sway = MathF.Sin(Phase * 0.6f) * 2.2f;
            canvas.Rotate(sway, 48, 82);
        }
        else
        {
            var bounce = MathF.Abs(MathF.Sin(Phase * 0.9f)) * 2.2f;
            canvas.Translate(0, -bounce);
        }

        DrawEars(canvas);
        DrawHead(canvas);
        DrawWhiskers(canvas);

        if (Mood == AssignmentKittenMood.Sleeping)
        {
            DrawSleeping(canvas);
        }
        else if (Mood == AssignmentKittenMood.Thoughtful)
        {
            DrawThoughtful(canvas);
        }
        else
        {
            DrawHappy(canvas);
        }

        canvas.RestoreState();
    }

    private static void DrawEars(ICanvas canvas)
    {
        canvas.FillColor = FurEar;

        var leftEar = new PathF();
        leftEar.MoveTo(20, 42);
        leftEar.CurveTo(15, 28, 17, 13, 25, 13);
        leftEar.CurveTo(32, 13, 39, 22, 43, 34);
        leftEar.Close();
        canvas.FillPath(leftEar, WindingMode.NonZero);

        var rightEar = new PathF();
        rightEar.MoveTo(76, 42);
        rightEar.CurveTo(81, 28, 79, 13, 71, 13);
        rightEar.CurveTo(64, 13, 57, 22, 53, 34);
        rightEar.Close();
        canvas.FillPath(rightEar, WindingMode.NonZero);

        canvas.FillColor = EarPink;

        var leftInner = new PathF();
        leftInner.MoveTo(25, 36);
        leftInner.CurveTo(22, 27, 23, 20, 27, 20);
        leftInner.CurveTo(31, 20, 35, 25, 38, 32);
        leftInner.Close();
        canvas.FillPath(leftInner, WindingMode.NonZero);

        var rightInner = new PathF();
        rightInner.MoveTo(71, 36);
        rightInner.CurveTo(74, 27, 73, 20, 69, 20);
        rightInner.CurveTo(65, 20, 61, 25, 58, 32);
        rightInner.Close();
        canvas.FillPath(rightInner, WindingMode.NonZero);
    }

    private static void DrawHead(ICanvas canvas)
    {
        canvas.FillColor = FurLight;
        canvas.FillEllipse(12, 20, 72, 66);

        canvas.Alpha = 0.55f;
        canvas.FillColor = FurHighlight;
        canvas.FillEllipse(21, 25, 30, 17);
        canvas.Alpha = 1f;

        canvas.Alpha = 0.5f;
        canvas.FillColor = CheekPink;
        canvas.FillEllipse(15, 55, 15, 9);
        canvas.FillEllipse(66, 55, 15, 9);
        canvas.Alpha = 1f;
    }

    private static void DrawWhiskers(ICanvas canvas)
    {
        canvas.Alpha = 0.6f;
        canvas.StrokeColor = Whisker;
        canvas.StrokeSize = 1.6f;
        canvas.StrokeLineCap = LineCap.Round;

        canvas.DrawLine(13, 51, 2, 48);
        canvas.DrawLine(13, 57, 2, 59);
        canvas.DrawLine(83, 51, 94, 48);
        canvas.DrawLine(83, 57, 94, 59);
        canvas.Alpha = 1f;
    }

    private static void DrawNose(ICanvas canvas)
    {
        canvas.FillColor = NosePink;
        var nose = new PathF();
        nose.MoveTo(44, 57);
        nose.LineTo(52, 57);
        nose.LineTo(48, 62);
        nose.Close();
        canvas.FillPath(nose, WindingMode.NonZero);
    }

    private void DrawSleeping(ICanvas canvas)
    {
        DrawNose(canvas);

        canvas.StrokeColor = EyeBrown;
        canvas.StrokeSize = 2.8f;
        canvas.StrokeLineCap = LineCap.Round;

        var eyes = new PathF();
        eyes.MoveTo(30, 50);
        eyes.QuadTo(34, 55, 39, 50);
        eyes.MoveTo(57, 50);
        eyes.QuadTo(62, 55, 66, 50);
        canvas.DrawPath(eyes);

        canvas.StrokeColor = MouthPink;
        canvas.StrokeSize = 2.2f;
        var mouth = new PathF();
        mouth.MoveTo(48, 62);
        mouth.QuadTo(45, 65, 42, 63);
        mouth.MoveTo(48, 62);
        mouth.QuadTo(51, 65, 54, 63);
        canvas.DrawPath(mouth);

        var bob = MathF.Sin(Phase * 0.8f) * 1.8f;
        var pulse = 0.55f + 0.45f * (0.5f + 0.5f * MathF.Sin(Phase * 1.3f));
        DrawZ(canvas, 88, 25 + bob, 8, pulse * 0.8f);
        DrawZ(canvas, 100, 13 - bob, 6, pulse);
    }

    private static void DrawZ(ICanvas canvas, float x, float y, float size, float alpha)
    {
        canvas.Alpha = alpha;
        canvas.StrokeColor = BubblePink;
        canvas.StrokeSize = 2.4f;
        canvas.StrokeLineJoin = LineJoin.Round;
        canvas.StrokeLineCap = LineCap.Round;

        var path = new PathF();
        path.MoveTo(x, y);
        path.LineTo(x + size, y);
        path.LineTo(x, y + size);
        path.LineTo(x + size, y + size);
        canvas.DrawPath(path);
        canvas.Alpha = 1f;
    }

    private void DrawThoughtful(ICanvas canvas)
    {
        DrawNose(canvas);

        canvas.FillColor = EyeBrown;
        canvas.FillEllipse(30, 44, 9, 10);
        canvas.FillEllipse(57, 44, 9, 10);

        canvas.FillColor = FurHighlight;
        canvas.FillEllipse(32, 46, 3, 3);
        canvas.FillEllipse(59, 46, 3, 3);

        canvas.StrokeColor = MouthPink;
        canvas.StrokeSize = 2.2f;
        canvas.StrokeLineCap = LineCap.Round;
        var mouth = new PathF();
        mouth.MoveTo(48, 62);
        mouth.QuadTo(45, 65, 42, 63);
        mouth.MoveTo(48, 62);
        mouth.QuadTo(51, 65, 54, 63);
        canvas.DrawPath(mouth);

        for (var i = 0; i < 3; i++)
        {
            var pulse = 0.5f + 0.5f * MathF.Sin(Phase * 1.4f - i * 0.7f);
            var radius = 2.6f + i * 0.9f + pulse * 0.7f;
            var cx = 91f + i * 8f;
            var cy = 33f - i * 10f;

            canvas.Alpha = 0.45f + 0.55f * pulse;
            canvas.FillColor = BubblePink;
            canvas.FillEllipse(cx - radius, cy - radius, radius * 2f, radius * 2f);
        }

        canvas.Alpha = 1f;
    }

    private void DrawHappy(ICanvas canvas)
    {
        DrawNose(canvas);

        canvas.StrokeColor = EyeBrown;
        canvas.StrokeSize = 2.8f;
        canvas.StrokeLineCap = LineCap.Round;

        var eyes = new PathF();
        eyes.MoveTo(30, 53);
        eyes.QuadTo(35, 46, 40, 53);
        eyes.MoveTo(57, 53);
        eyes.QuadTo(62, 46, 67, 53);
        canvas.DrawPath(eyes);

        canvas.StrokeColor = MouthPink;
        canvas.StrokeSize = 2.2f;
        var mouth = new PathF();
        mouth.MoveTo(48, 62);
        mouth.QuadTo(44, 68, 39, 64);
        mouth.MoveTo(48, 62);
        mouth.QuadTo(52, 68, 57, 64);
        canvas.DrawPath(mouth);

        var twinkle = 0.4f + 0.6f * (0.5f + 0.5f * MathF.Sin(Phase * 1.6f));
        canvas.Alpha = twinkle;
        canvas.FillColor = StarGold;

        var star = new PathF();
        star.MoveTo(86, 11);
        star.LineTo(88, 16);
        star.LineTo(93, 18);
        star.LineTo(88, 20);
        star.LineTo(86, 25);
        star.LineTo(84, 20);
        star.LineTo(79, 18);
        star.LineTo(84, 16);
        star.Close();
        canvas.FillPath(star, WindingMode.NonZero);
        canvas.Alpha = 1f;

        canvas.FillColor = BubblePink;
        var heart = new PathF();
        heart.MoveTo(105, 23);
        heart.CurveTo(100, 17, 94, 22, 105, 31);
        heart.CurveTo(116, 22, 110, 17, 105, 23);
        heart.Close();
        canvas.FillPath(heart, WindingMode.NonZero);
    }
}
