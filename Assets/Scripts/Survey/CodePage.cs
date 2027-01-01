using System;
using System.Globalization;
using System.Text;

// Draws the printable A4 page with the building code. PDF keeps the exact size, which the position depends on.
public static class CodePage
{
    public const int CodeMillimeters = 160;

    const float PageWidth = 210f;
    const float PageHeight = 297f;
    const float Left = (PageWidth - CodeMillimeters) * 0.5f;
    const float CodeTop = 66f;
    const float RulerTop = 272f;
    const float PointsPerMillimeter = 72f / 25.4f;
    const string Purple = "0.290 0.129 0.271";
    const string Gold = "1 0.741 0.220";

    public static byte[] Build(QrModules modules, int rooms, DateTime date)
    {
        var content = new StringBuilder(64 * 1024);
        content.Append(Number(PointsPerMillimeter)).Append(" 0 0 ").Append(Number(PointsPerMillimeter)).Append(" 0 0 cm\n");

        Text(content, Purple, "F2", 15f, Left, 33f, "ARiadne");
        Text(content, Purple, "F1", 6f, Left, 44f, "Open the app and point the phone at this code.");
        Thread(content);
        Code(content, modules);

        string info = rooms.ToString(CultureInfo.InvariantCulture) + (rooms == 1 ? " room, " : " rooms, ")
            + date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        Text(content, Purple, "F1", 5f, Left, CodeTop + CodeMillimeters + 12f, info);
        Text(content, Purple, "F1", 4f, Left, CodeTop + CodeMillimeters + 20f, "Hang it straight and flat on the wall at the starting point of the map.");
        Ruler(content);
        return Assemble(content.ToString());
    }

    static void Code(StringBuilder content, QrModules modules)
    {
        float cell = CodeMillimeters / (float)modules.Size;
        content.Append("0 g\n");
        for (int row = 0; row < modules.Size; row++)
        {
            int start = -1;
            for (int column = 0; column <= modules.Size; column++)
            {
                bool dark = column < modules.Size && modules[column, row];
                if (dark && start < 0)
                {
                    start = column;
                }
                else if (!dark && start >= 0)
                {
                    // Runs of dark modules become one rectangle, so no thin white lines appear between them.
                    Rectangle(content, Left + start * cell, CodeTop + row * cell, (column - start) * cell, cell);
                    start = -1;
                }
            }
        }

        content.Append("f\n");
    }

    static void Thread(StringBuilder content)
    {
        float y = PageHeight - 53f;
        float wave = CodeMillimeters / 8f;
        for (int pass = 0; pass < 2; pass++)
        {
            content.Append(pass == 0 ? Purple : Gold).Append(" RG ").Append(pass == 0 ? "2.6" : "1.4").Append(" w 1 J\n");
            content.Append(Number(Left + 1.3f)).Append(' ').Append(Number(y)).Append(" m\n");
            for (int i = 0; i < 8; i++)
            {
                float x = Left + 1.3f + i * (wave - 0.325f);
                float height = i % 2 == 0 ? 4f : -4f;
                content.Append(Number(x + wave * 0.35f)).Append(' ').Append(Number(y + height)).Append(' ')
                    .Append(Number(x + wave * 0.65f)).Append(' ').Append(Number(y + height)).Append(' ')
                    .Append(Number(x + wave - 0.325f)).Append(' ').Append(Number(y)).Append(" c\n");
            }

            content.Append("S\n");
        }
    }

    // Lets people check the print with a ruler, because printers like to shrink pages.
    static void Ruler(StringBuilder content)
    {
        content.Append("0.3 G 0.3 w 0 J\n");
        Line(content, Left, RulerTop, Left + 100f, RulerTop);
        Line(content, Left, RulerTop - 2f, Left, RulerTop + 2f);
        Line(content, Left + 100f, RulerTop - 2f, Left + 100f, RulerTop + 2f);
        content.Append("S\n");
        Text(content, "0.3 0.3 0.3", "F1", 4f, Left, RulerTop + 8f, "Print at 100% size. This line must be exactly 10 cm long.");
    }

    static void Line(StringBuilder content, float x1, float y1, float x2, float y2)
    {
        content.Append(Number(x1)).Append(' ').Append(Number(PageHeight - y1)).Append(" m ")
            .Append(Number(x2)).Append(' ').Append(Number(PageHeight - y2)).Append(" l\n");
    }

    static void Rectangle(StringBuilder content, float x, float y, float width, float height)
    {
        content.Append(Number(x)).Append(' ').Append(Number(PageHeight - y - height)).Append(' ')
            .Append(Number(width)).Append(' ').Append(Number(height)).Append(" re\n");
    }

    static void Text(StringBuilder content, string color, string font, float size, float x, float y, string text)
    {
        content.Append("BT ").Append(color).Append(" rg /").Append(font).Append(' ').Append(Number(size)).Append(" Tf ")
            .Append(Number(x)).Append(' ').Append(Number(PageHeight - y)).Append(" Td (")
            .Append(text.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)")).Append(") Tj ET\n");
    }

    static byte[] Assemble(string content)
    {
        string size = Number(PageWidth * PointsPerMillimeter) + " " + Number(PageHeight * PointsPerMillimeter);
        string[] objects =
        {
            "<< /Type /Catalog /Pages 2 0 R /ViewerPreferences << /PrintScaling /None >> >>",
            "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 " + size
                + "] /Contents 4 0 R /Resources << /Font << /F1 5 0 R /F2 6 0 R >> >> >>",
            "<< /Length " + content.Length.ToString(CultureInfo.InvariantCulture) + " >>\nstream\n" + content + "\nendstream",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold >>"
        };

        var file = new StringBuilder(content.Length + 1024);
        file.Append("%PDF-1.6\n");
        var offsets = new int[objects.Length];
        for (int i = 0; i < objects.Length; i++)
        {
            offsets[i] = file.Length;
            file.Append(i + 1).Append(" 0 obj\n").Append(objects[i]).Append("\nendobj\n");
        }

        int table = file.Length;
        file.Append("xref\n0 ").Append(objects.Length + 1).Append("\n0000000000 65535 f \n");
        for (int i = 0; i < offsets.Length; i++)
            file.Append(offsets[i].ToString("D10", CultureInfo.InvariantCulture)).Append(" 00000 n \n");
        file.Append("trailer\n<< /Size ").Append(objects.Length + 1).Append(" /Root 1 0 R >>\nstartxref\n")
            .Append(table).Append("\n%%EOF\n");

        // Everything above is plain ASCII, so characters and bytes match and the offsets are right.
        return Encoding.ASCII.GetBytes(file.ToString());
    }

    static string Number(float value)
    {
        return value.ToString("0.####", CultureInfo.InvariantCulture);
    }
}
