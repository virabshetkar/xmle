namespace xmle.Models;

public record XmlToCsvRequest(string xmlFilePath, string csvFilePath, string rootPath, string rowPath, Dictionary<string, string> map);