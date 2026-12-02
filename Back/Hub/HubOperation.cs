using Microsoft.AspNetCore.JsonPatch.SystemTextJson.Operations;

namespace Back.Hub;

public class HubOperation(string type, object id, List<string> fields, Operation operation)
{
    public string Type { get; set; } = type;
    public Operation Operation { get; set; } = operation;
    public object Id { get; set; } = id;
    public List<string> Fields { get; set; } = fields;
}