using System.Text;

namespace Project.DBC.Parser.Models;

public readonly struct DbcToken
{
    public DbcToken(string value, bool isQuoted)
    {
        Value = value;
        IsQuoted = isQuoted;
    }

    public string Value { get; }

    public bool IsQuoted { get; }

    public override string ToString() => IsQuoted ? $"\"{Value}\"" : Value;
}
