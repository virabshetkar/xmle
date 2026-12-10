namespace xmle.Models;

public record ViewXmlAsJsonRequest
(
    string xmlFilePath,
    string rootPath,
    string rowPath,
    Dictionary<string, string> map
);