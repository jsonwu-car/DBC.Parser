using Project.DBC.Parser.Models;
using Project.DBC.Parser.Services;

namespace Project.DBC.Parser.Interface;

public interface IDbcStatementParser
{
    void Parse(DbcStatement statement, DbcParseContext context);
}
