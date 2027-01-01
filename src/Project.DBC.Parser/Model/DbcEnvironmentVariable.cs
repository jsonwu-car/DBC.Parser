using Project.Comm;

namespace Project.DBC.Parser.Model;

public sealed class DbcEnvironmentVariable : ModelBase
{
    private string _name;
    private DbcEnvironmentVariableType _type;
    private double _minimum;
    private double _maximum;
    private string _unit = string.Empty;
    private double _initialValue;
    private int _index;
    private DbcAccessType _access = DbcAccessType.Unrestricted;
    private string? _comment;

    public DbcEnvironmentVariable(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Environment variable name must not be empty.", nameof(name));
        _name = name;
    }

    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    public DbcEnvironmentVariableType Type
    {
        get => _type;
        set => SetProperty(ref _type, value);
    }

    public double Minimum
    {
        get => _minimum;
        set => SetProperty(ref _minimum, value);
    }

    public double Maximum
    {
        get => _maximum;
        set => SetProperty(ref _maximum, value);
    }

    public string Unit
    {
        get => _unit;
        set => SetProperty(ref _unit, value);
    }

    public double InitialValue
    {
        get => _initialValue;
        set => SetProperty(ref _initialValue, value);
    }

    public int Index
    {
        get => _index;
        set => SetProperty(ref _index, value);
    }

    public DbcAccessType Access
    {
        get => _access;
        set => SetProperty(ref _access, value);
    }

    public List<string> AccessNodes { get; } = new();

    public string? Comment
    {
        get => _comment;
        set => SetProperty(ref _comment, value);
    }

    public DbcAttributeCollection Attributes { get; } = new();

    public override string ToString() => Name;
}
