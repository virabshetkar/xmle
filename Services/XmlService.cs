using System.Xml;

using Newtonsoft.Json;

using xmle.Models;
using xmle.Utils;

namespace xmle.Services;

public interface IXmlService
{
    public IList<IDictionary<string, string>> GetDataFromXml(ViewXmlAsJsonRequest input);
    public string ViewXmlAsJson(ViewXmlAsJsonRequest input);
}

public class XmlService : IXmlService
{
    public XmlService()
    {

    }

    private static void ValidateXmlElement(XmlNode? node)
    {
        if (node is null) throw new Exception("Could not find Node");
        if (node.HasChildNodes)
        {
            if (node.ChildNodes.Count > 1 || !(node.FirstChild is XmlText || node.FirstChild is XmlCDataSection))
                throw new Exception("You are rewritting a parent node. We do not allow this currently");
        }
    }

    public string ViewXmlAsJson(ViewXmlAsJsonRequest input)
    {
        var res = GetDataFromXml(input);

        return JsonConvert.SerializeObject(res, Newtonsoft.Json.Formatting.Indented);
    }

    public IList<IDictionary<string, string>> GetDataFromXml(ViewXmlAsJsonRequest input)
    {
        var (xmlFilePath, rootPath, rowPath, map) = input;

        var xml = XmlUtils.LoadXml(xmlFilePath);

        XmlNode rn = XmlUtils.SelectSingleNode(xml, rootPath);

        var rows = XmlUtils.SelectChildNodes(rn, input.rowPath);
        if (rows is null) return new List<IDictionary<string, string>>();

        IList<IDictionary<string, string>> res = new List<IDictionary<string, string>>();

        foreach (var row in rows)
        {
            if (row is XmlElement)
            {
                var dict = new Dictionary<string, string>();

                foreach (var (title, colPath) in map)
                {
                    var field = ((XmlElement)row).SelectSingleNode(colPath);
                    if (field is not null && field.HasChildNodes && (field.FirstChild is XmlCDataSection || field.FirstChild is XmlText))
                    {
                        dict[title] = field.FirstChild.InnerText;
                        continue;
                    }
                    dict[title] = field?.InnerText ?? "";
                }

                res.Add(dict);
            }
            else throw new ArgumentException("Row is not an XmlElement");
        }
        return res;
    }
}