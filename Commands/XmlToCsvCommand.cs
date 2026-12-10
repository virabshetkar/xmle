using System.CommandLine;

using xmle.Models;
using xmle.Services;

namespace xmle.Commands;

public class XmlToCsvCommand : Command
{
    private readonly IXmlToCsvService service;
    private readonly Argument<string> xmlPathArgument = new("xml-path") { };
    private readonly Argument<string> csvPathArgument = new("csv-path") { };

    private readonly Option<string> rootPathOption;
    private readonly Option<string> rowPathOption;
    private readonly Option<Dictionary<string, string>> mapOption;

    public XmlToCsvCommand(IXmlToCsvService service, IConfigService config) : base("xml-csv", "Convert xml to csv")
    {
        rootPathOption = new("root-path", "-r", "--root") { Required = true, DefaultValueFactory = res => config.GetConfig()?.RootPath ?? "" };
        rowPathOption = new("row-path", "-n", "--node") { Required = true, DefaultValueFactory = res => config.GetConfig()?.RowPath ?? "" };

        mapOption = new("map", "-m", "--map")
        {
            Required = true,
            DefaultValueFactory = res => config.GetConfig()?.Map ?? new Dictionary<string, string>(),
            CustomParser = result =>
            {
                if (result.Tokens.Count < 1)
                {
                    result.AddError("--map requires atleast an argument");
                    return null;
                }
                var res = new Dictionary<string, string>();

                foreach (var r in result.Tokens)
                {
                    var arg = r.Value.Split(":");
                    if (arg.Count() != 2)
                    {
                        result.AddError("Map requires key:value");
                        return null;
                    }
                    res.Add(arg[0], arg[1]);
                }

                return res;
            }
        };
        Add(xmlPathArgument);
        Add(csvPathArgument);

        Add(rootPathOption);
        Add(rowPathOption);
        Add(mapOption);

        SetAction(ActionHandler);
        this.service = service;
    }

    private void ActionHandler(ParseResult result)
    {
        var input = GetParsedValues(result);
        service.CovertXmlToCsv(input);
    }

    private XmlToCsvRequest GetParsedValues(ParseResult res)
    {
        var xmlFilePath = res.GetRequiredValue(xmlPathArgument);
        var csvFilePath = res.GetRequiredValue(csvPathArgument);
        var rootPath = res.GetRequiredValue(rootPathOption);
        var rowPath = res.GetRequiredValue(rowPathOption);
        var map = res.GetRequiredValue(mapOption);

        return new XmlToCsvRequest(xmlFilePath, csvFilePath, rootPath, rowPath, map);
    }
}