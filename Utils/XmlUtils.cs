using System.Xml;

namespace xmle.Utils;

public static class XmlUtils
{
    public static XmlDocument LoadXml(string xmlFilePath)
    {
        var filePath = FileUtil.GetFullPath(xmlFilePath);
        var xrs = new XmlReaderSettings { IgnoreWhitespace = true };
        var reader = XmlReader.Create(filePath, xrs);
        var doc = new XmlDocument();
        doc.Load(reader);
        return doc;
    }

    public static XmlNode SelectSingleNode(XmlDocument doc, string xpath)
    {
        var nodes = doc.SelectNodes(xpath);

        if (nodes is null || nodes.Count == 0)
            throw new Exception($"Could not find element at path: \"{xpath}\"");

        if (nodes.Count > 1)
            throw new Exception($"Found multiple values at path: \"{xpath}\"");

        return nodes[0]!;
    }

    public static IList<XmlNode> SelectChildNodes(XmlNode node, string name)
    {
        if (node is null) throw new ArgumentNullException(nameof(node));
        var nodes = node.SelectNodes(name);
        return nodes?.Cast<XmlNode>().ToList() ?? new List<XmlNode>();
    }

    public static void SortChildNodes(XmlNode root, string childName, string sortKey, bool descending = false)
    {
        if (root is null) throw new ArgumentNullException(nameof(root));
        if (string.IsNullOrWhiteSpace(childName)) throw new ArgumentException("Child name cannot be empty", nameof(childName));
        if (string.IsNullOrWhiteSpace(sortKey)) throw new ArgumentException("Sort key cannot be empty", nameof(sortKey));

        var nodes = SelectChildNodes(root, childName);
        if (nodes.Count < 2) return;

        var withKey = new List<(XmlNode Node, string Key)>();
        var withoutKey = new List<XmlNode>();

        foreach (var node in nodes)
        {
            if (TryGetSortKey(node, sortKey, out var key))
                withKey.Add((node, key));
            else
                withoutKey.Add(node);
        }

        var comparer = StringComparer.Ordinal;
        var ordered = (descending
                ? withKey.OrderByDescending(x => x.Key, comparer)
                : withKey.OrderBy(x => x.Key, comparer))
            .Select(x => x.Node)
            .ToList();

        ordered.AddRange(withoutKey);

        var target = new HashSet<XmlNode>(nodes);
        var next = 0;

        foreach (var node in root.ChildNodes.Cast<XmlNode>().ToList())
            root.AppendChild(target.Contains(node) ? ordered[next++] : node);
    }

    private static bool TryGetSortKey(XmlNode node, string sortKey, out string key)
    {
        var selected = node.SelectSingleNode(sortKey);
        key = selected?.InnerText ?? string.Empty;
        return selected is not null && !string.IsNullOrWhiteSpace(key);
    }

    public static XmlNode AddChildNode(XmlNode node, string name, string value)
    {
        if (name.StartsWith("./")) name = name[2..];

        if (node is null) throw new ArgumentNullException(nameof(node));
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name cannot be empty", nameof(name));

        if (node is not XmlElement element)
            throw new ArgumentException("Node must be an XmlElement", nameof(node));

        var doc = element.OwnerDocument
            ?? throw new InvalidOperationException("Node has no owning document");

        if (name.StartsWith('@'))
        {
            var attributeName = name[1..];
            if (string.IsNullOrWhiteSpace(attributeName))
                throw new ArgumentException("Attribute name cannot be empty", nameof(name));

            element.SetAttribute(attributeName, value);
            return element.Attributes[attributeName]!;
        }

        var child = doc.CreateElement(name);
        child.InnerText = value;
        element.AppendChild(child);
        return child;
    }

    public static XmlNode UpsertChildNode(XmlNode node, string name, string value)
    {
        if (name.StartsWith("./")) name = name[2..];

        if (node is null) throw new ArgumentNullException(nameof(node));
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name cannot be empty", nameof(name));

        if (node is not XmlElement element)
            throw new ArgumentException("Node must be an XmlElement", nameof(node));

        var doc = element.OwnerDocument
            ?? throw new InvalidOperationException("Node has no owning document");

        if (name.StartsWith('@'))
        {
            var attributeName = name[1..];
            if (string.IsNullOrWhiteSpace(attributeName))
                throw new ArgumentException("Attribute name cannot be empty", nameof(name));

            element.SetAttribute(attributeName, value);
            return element.Attributes[attributeName]!;
        }

        var child = element.ChildNodes
            .OfType<XmlElement>()
            .FirstOrDefault(c => c.Name == name);

        var useCData = child?.FirstChild is XmlCDataSection || RequiresCData(value);

        if (child is null)
        {
            child = doc.CreateElement(name);
            element.AppendChild(child);
        }
        else
        {
            child.RemoveAll();
        }

        child.AppendChild(CreateValueNode(doc, value, useCData));
        return child;
    }

    private static bool RequiresCData(string value)
    {
        return value.IndexOfAny(new[] { '<', '&' }) >= 0;
    }

    private static XmlNode CreateValueNode(XmlDocument doc, string value, bool useCData)
    {
        return useCData ? doc.CreateCDataSection(value) : doc.CreateTextNode(value);
    }
}