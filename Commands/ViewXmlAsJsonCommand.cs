using System.CommandLine;
using System.Text.Json;

using xmle.Models;
using xmle.Services;

public class ViewXmlAsJsonCommand : Command
{
    private readonly TextWriter writer;
    private readonly IXmlService xmlService;

    private Argument<string> xmlPathArgument = new("xml-path") { };

    private Option<string> rootPathOption;
    private Option<string> rowPathOption;
    private Option<Dictionary<string, string>> mapOption;

    public ViewXmlAsJsonCommand(IConfigService config, TextWriter writer, IXmlService xmlService) : base("view-xml", "View Xml as Json")
    {
        this.writer = writer;
        this.xmlService = xmlService;

        rootPathOption = new("root-path", "-r", "--root")
        {
            Required = true,
            DefaultValueFactory = (res) => { return config.GetConfig()?.RootPath ?? ""; }
        };

        rowPathOption = new("row-path", "-n", "--node")
        {
            Required = true,
            DefaultValueFactory = res => config.GetConfig()?.RowPath ?? ""
        };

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
        Add(rootPathOption);
        Add(rowPathOption);
        Add(mapOption);

        SetAction(ActionHandler);
    }

    private void ActionHandler(ParseResult result)
    {
        var parsedValues = GetParsedValues(result);

        writer.WriteLine(xmlService.ViewXmlAsJson(parsedValues));
    }

    private ViewXmlAsJsonRequest GetParsedValues(ParseResult result)
    {
        string xmlPath = result.GetRequiredValue(xmlPathArgument);
        string rootPath = result.GetRequiredValue(rootPathOption);
        string rowPath = result.GetRequiredValue(rowPathOption);
        Dictionary<string, string> map = result.GetRequiredValue(mapOption);

        return new ViewXmlAsJsonRequest(xmlPath, rootPath, rowPath, map);
    }
}