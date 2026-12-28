namespace DBC.Parser.Model;

public sealed class DbcEnvironmentVariable
{
    public DbcEnvironmentVariable(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Environment variable name must not be empty.", nameof(name));
        Name = name;
    }

    public string Name { get; set; }

    public DbcEnvironmentVariableType Type { get; set; }

    public double Minimum { get; set; }

    public double Maximum { get; set; }

    public string Unit { get; set; } = string.Empty;

    public double InitialValue { get; set; }

    public int Index { get; set; }

    public DbcAccessType Access { get; set; } = DbcAccessType.Unrestricted;

    public List<string> AccessNodes { get; } = new();

    public string? Comment { get; set; }

    public DbcAttributeCollection Attributes { get; } = new();

    public override string ToString() => Name;
}
