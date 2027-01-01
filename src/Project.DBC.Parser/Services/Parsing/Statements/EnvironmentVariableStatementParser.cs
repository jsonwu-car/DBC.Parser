using System.Globalization;
using System.Text.RegularExpressions;
using Project.DBC.Parser.Comm;
using Project.DBC.Parser.Models;
using Project.DBC.Parser.Interface;

namespace Project.DBC.Parser.Services;

internal sealed class EnvironmentVariableStatementParser : IDbcStatementParser
{
    private const string AccessPrefix = "DUMMY_NODE_VECTOR";

    private static readonly Regex Pattern = new(
        @"^(?<name>[^\s:]+)\s*:\s*(?<type>[01])\s*" +
        @"\[\s*(?<min>[^|\]]+)\|(?<max>[^\]]+)\]\s*" +
        @"""(?<unit>[^""]*)""\s*" +
        @"(?<initial>[^\s]+)\s+(?<index>-?\d+)\s+(?<access>[^\s;]+)\s*(?<nodes>[^;]*)\s*;?\s*$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public void Parse(DbcStatement statement, DbcParseContext context)
    {
        var match = Pattern.Match(statement.Body);
        if (!match.Success)
        {
            context.Error(statement, "EV_ statement has an unexpected format.");
            return;
        }

        var environment = new DbcEnvironmentVariable(match.Groups["name"].Value)
        {
            Type = match.Groups["type"].Value == "1"
                ? DbcEnvironmentVariableType.Float
                : DbcEnvironmentVariableType.Integer,
            Minimum = DbcParseHelpers.ParseDouble(match.Groups["min"].Value, statement, context, "minimum"),
            Maximum = DbcParseHelpers.ParseDouble(match.Groups["max"].Value, statement, context, "maximum"),
            Unit = match.Groups["unit"].Value,
            InitialValue = DbcParseHelpers.ParseDouble(match.Groups["initial"].Value, statement, context, "initial value")
        };

        if (int.TryParse(match.Groups["index"].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var index))
            environment.Index = index;

        var accessText = match.Groups["access"].Value;
        if (accessText.StartsWith(AccessPrefix, StringComparison.OrdinalIgnoreCase))
            accessText = accessText.Substring(AccessPrefix.Length);

        if (int.TryParse(accessText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var accessValue))
        {
            environment.Access = accessValue switch
            {
                0 => DbcAccessType.Unrestricted,
                2 => DbcAccessType.Write,
                3 => DbcAccessType.ReadWrite,
                8001 => DbcAccessType.Read,
                _ => DbcAccessType.Unrestricted
            };
        }

        environment.AccessNodes.AddRange(DbcParseHelpers.SplitNames(match.Groups["nodes"].Value));

        var existing = context.Document.FindEnvironmentVariable(environment.Name);
        if (existing != null)
        {
            context.Warning(statement, $"Environment variable '{environment.Name}' is defined more than once.");
            context.Document.EnvironmentVariables.Remove(existing);
        }

        context.Document.EnvironmentVariables.Add(environment);
    }
}
