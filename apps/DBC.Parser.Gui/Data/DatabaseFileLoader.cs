using System.IO;
using System.Reflection;
using DBC.Parser.Model;
using DBC.Parser.Parsing;

namespace DBC.Parser.Gui.Data;

public static class DatabaseFileLoader
{
    public static DbcParseResult? TryLoadEmbeddedDesktop()
    {
        try
        {
            var assembly = Assembly.GetExecutingAssembly();
            var name = assembly.GetManifestResourceNames()
                .FirstOrDefault(n => n.EndsWith("desktop-dbc.dbc", StringComparison.OrdinalIgnoreCase));
            if (name is null)
                return null;
            using var stream = assembly.GetManifestResourceStream(name);
            if (stream is null)
                return null;
            return DbcFile.Parse(stream);
        }
        catch
        {
            return null;
        }
    }

    public static DbcParseResult ParseText(string text) => DbcFile.Parse(text);
}
