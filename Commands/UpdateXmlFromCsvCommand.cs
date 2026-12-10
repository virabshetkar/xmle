using System.CommandLine;

using xmle.Models;
using xmle.Services;

namespace xmle.Commands;

public class UpdateXmlFromCsvCommand : Command
{
    private readonly IUpdateXmlFromCsvService service;
    private readonly IConfigService configService;
    private readonly Argument<string> xmlFilePathArgument = new("xml-path") { };
    private readonly Argument<string> csvFilePathArgument = new("csv-path") { };

    private Option<string> rootNodeXPathOption;
    private Option<string> rowNodeOption;
    private Option<string> keyOption;
    private Option<Dictionary<string, string>> mapOption;

    public UpdateXmlFromCsvCommand(IUpdateXmlFromCsvService service, IConfigService configService, TextWriter writer) : base("update", "Update XML from CSV")
    {
        this.service = service;
        this.configService = configService;

        var config = configService.GetConfig() ?? new XmleConfiguration();

        rootNodeXPathOption = new("root-node-xpath", "-r", "--root")
        {
            Required = false,
            DefaultValueFactory = res => config.RootPath ?? ""
        };

        rowNodeOption = new("row-node", "-n", "--node")
        {
            Required = false,
            DefaultValueFactory = res => config.RowPath ?? ""
        };

        keyOption = new("key", "-k", "--key")
        {
            Required = false,
            DefaultValueFactory = res => config.KeyTitle ?? ""
        };

        mapOption = new("map", "-m", "--map")
        {
            Required = true,
            DefaultValueFactory = res => config.Map ?? new Dictionary<string, string>(),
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


        Add(xmlFilePathArgument);
        Add(csvFilePathArgument);

        Add(rootNodeXPathOption);
        Add(rowNodeOption);
        Add(keyOption);
        Add(mapOption);

        SetAction(ActionHandler);
    }

    private void ActionHandler(ParseResult result)
    {
        var input = GetParsedValues(result);

        if (string.IsNullOrEmpty(input.Key))
            throw new Exception("Key not provided - set 'keyTitle' in .xmle.json or --key option");

        if (string.IsNullOrEmpty(input.RowNode))
            throw new Exception("Row node not provided - set 'rowPath' in .xmle.json or --row-node option");

        service.UpdateXmlFromCsv(input);
    }

    private UpdateXmlFromCsvRequest GetParsedValues(ParseResult result)
    {
        string xmlFilePath = result.GetRequiredValue(xmlFilePathArgument);
        string csvFilePath = result.GetRequiredValue(csvFilePathArgument);
        string rootNodeXPath = result.GetRequiredValue(rootNodeXPathOption);
        string rowNode = result.GetRequiredValue(rowNodeOption);
        string key = result.GetRequiredValue(keyOption);
        var map = result.GetRequiredValue(mapOption);

        return new UpdateXmlFromCsvRequest(xmlFilePath, csvFilePath, rootNodeXPath, rowNode, map, key);
    }
}