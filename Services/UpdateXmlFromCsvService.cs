using System.Xml;

using xmle.Models;
using xmle.Utils;

namespace xmle.Services;

public interface IUpdateXmlFromCsvService
{
    bool UpdateXmlFromCsv(UpdateXmlFromCsvRequest input);
}

public class UpdateXmlFromCsvService : IUpdateXmlFromCsvService
{
    public bool UpdateXmlFromCsv(UpdateXmlFromCsvRequest input)
    {
        var xmlDoc = XmlUtils.LoadXml(input.XmlFilePath);
        var rows = CsvUtils.ReadAllRecords(input.CsvFilePath);

        var rootNode = xmlDoc.SelectNodes(input.RootNodeXPath);
        if (rootNode is null || rootNode.Count == 0)
            throw new Exception($"Could not find root node with XPath: \"{input.RootNodeXPath}\"");
        if (rootNode.Count != 1)
            throw new Exception("Multiple root nodes found");

        var tableRoot = rootNode[0];
        if (tableRoot is null) throw new Exception("Table not found");

        var rowsInXml = tableRoot.SelectNodes(input.RowNode)?.Cast<XmlNode>()?.ToList();

        if (rowsInXml is null || rowsInXml.Count == 0)
            throw new Exception($"Could not find any row nodes with name: \"{input.RowNode}\"");

        if (!input.map.TryGetValue(input.Key, out var keyPath))
            throw new Exception("No unique key found in map");

        var keyName = keyPath.StartsWith("./") ? keyPath[2..] : keyPath;


        foreach (var row in rows)
        {
            var keyValue = row[input.Key];
            var keyExpression = keyName.StartsWith("@")
                ? $"{input.RowNode}[{keyName}={XPathLiteral(keyValue)}]"
                : $"{input.RowNode}[{keyName}[.={XPathLiteral(keyValue)}]]";
            var element = tableRoot.SelectSingleNode(keyExpression);
            if (element is not null && element is XmlElement)
            {
                foreach (var (key, value) in row)
                {
                    XmlUtils.UpsertChildNode(element, input.map[key], value);
                }
            }
            else
            {
                var item = tableRoot.OwnerDocument?.CreateElement(input.RowNode);
                if (item is null) throw new Exception("Could not create node in XML document");

                foreach (var (key, value) in row)
                {
                    XmlUtils.AddChildNode(item, input.map[key], value);
                }

                tableRoot.AppendChild(item);
            }
        }

        XmlUtils.SortChildNodes(tableRoot, input.RowNode, input.map[input.Key]);

        xmlDoc.Save(FileUtil.GetFullPath(input.XmlFilePath));
        return true;
    }

    private static string XPathLiteral(string value)
    {
        if (!value.Contains('\''))
            return $"'{value}'";

        if (!value.Contains('"'))
            return $"\"{value}\"";

        var parts = value.Split('\'');
        return "concat('" + string.Join("', \"'\", '", parts) + "')";
    }
}