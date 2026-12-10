namespace xmle.Models;

public record UpdateXmlFromCsvRequest(
    string XmlFilePath,
    string CsvFilePath,
    string RootNodeXPath,
    string RowNode,
    Dictionary<string, string> map,
    string Key
);