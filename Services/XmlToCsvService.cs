using System.Globalization;

using CsvHelper;
using CsvHelper.Configuration;

using xmle.Models;
using xmle.Utils;

namespace xmle.Services;

public interface IXmlToCsvService
{
    void CovertXmlToCsv(XmlToCsvRequest input);
}

public class XmlToCsvService : IXmlToCsvService
{
    private readonly IXmlService xmlService;

    public XmlToCsvService(IXmlService xmlService)
    {
        this.xmlService = xmlService;
    }


    public void CovertXmlToCsv(XmlToCsvRequest input)
    {
        var (xmlFilePath, csvFilePath, rootPath, rowPath, map) = input;

        var csvPath = FileUtil.GetFullPath2(csvFilePath);

        var data = xmlService.GetDataFromXml(new ViewXmlAsJsonRequest(xmlFilePath, rootPath, rowPath, map));

        var config = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            NewLine = Environment.NewLine,
        };

        using var stream = new StreamWriter(csvPath);
        using var writer = new CsvWriter(stream, config);

        foreach (var key in map.Keys)
        {
            writer.WriteField(key);
        }
        writer.NextRecord();

        foreach (var row in data)
        {
            foreach (var key in map.Keys)
            {
                writer.WriteField(row.TryGetValue(key, out var value) ? value : "");
            }
            writer.NextRecord();
        }
    }
}