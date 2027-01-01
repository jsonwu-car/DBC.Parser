using Project.DBC.Parser.Parsing.Statements;

namespace Project.DBC.Parser.Parsing;

public static class DbcStatementParserFactory
{
    public static DbcStatementParserRegistry CreateDefault()
    {
        var registry = new DbcStatementParserRegistry();

        registry.Register("VERSION", new VersionStatementParser());
        registry.Register("NS_", new NamespaceStatementParser());
        registry.Register("BS_", new BitTimingStatementParser());
        registry.Register("BU_", new NodeStatementParser());
        registry.Register("BO_", new MessageStatementParser());
        registry.Register("SG_", new SignalStatementParser());
        registry.Register("CM_", new CommentStatementParser());
        registry.Register("EV_", new EnvironmentVariableStatementParser());

        registry.Register(new AttributeDefinitionStatementParser(), "BA_DEF_", "BA_DEF_REL_");
        registry.Register(new AttributeDefaultStatementParser(), "BA_DEF_DEF_", "BA_DEF_DEF_REL_");
        registry.Register("BA_", new AttributeValueStatementParser());
        registry.Register("VAL_", new ValueDescriptionStatementParser());
        registry.Register("VAL_TABLE_", new ValueTableStatementParser());
        registry.Register("SIG_VALTYPE_", new SignalValueTypeStatementParser());
        registry.Register("SIG_GROUP_", new SignalGroupStatementParser());
        registry.Register("BO_TX_BU_", new MessageTransmitterStatementParser());

        var unsupported = new UnsupportedStatementParser();
        registry.Register(
            unsupported,
            "BA_REL_",
            "SG_MUL_VAL_",
            "EV_DATA_",
            "ENVVAR_DATA_",
            "SGTYPE_",
            "SGTYPE_VAL_",
            "BA_DEF_SGTYPE_",
            "BA_SGTYPE_",
            "SIG_TYPE_REF_",
            "SIGTYPE_VALTYPE_",
            "CAT_DEF_",
            "CAT_",
            "FILTER");

        return registry;
    }
}
