using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Back.Controllers.Sys;

[Route("api/[controller]")]
[ApiController]
[Authorize(Roles = DefaultService.ACCESS)]
public class CommonController(IDbContextFactory<DataContext> dataContextFactory, IConfiguration configuration) : ControllerBase
{
    private readonly string _basePath = configuration.GetValue<string>("FileStorage") ?? throw new InvalidOperationException("Не найден FileStorage.");

    [HttpGet, Route("[action]")]
    public IActionResult Meta()
    {
        using var context = dataContextFactory.CreateDbContext();
        return Ok(Data.DataTypes.ToDictionary(x => x.Key, x => context.GetMetaData(x.Value.Type, x.Key, HttpContext)));
    }

    [HttpGet, Route("[action]/{type}")]
    public IActionResult Meta(string type)
    {
        using var context = dataContextFactory.CreateDbContext();
        if (Data.DataTypes.TryGetValue(type, out var value)) return Ok(context.GetMetaData(value.Type, type, HttpContext));
        else return NotFound(string.Format(Errors.NOT_FOUND_TYPE, type));
    }

    [HttpPost, Route("[action]")]
    public async Task<IActionResult> AddFiles([FromQuery] string path, [FromBody] Dictionary<string, string> files)
    {
        var folder = FileFolder(path, files.Keys);
        if (folder is null) return BadRequest("Недопустимый путь к файлу.");
        Directory.CreateDirectory(folder);
        foreach (var file in files)
        {
            var fileBytes = Convert.FromBase64String(file.Value);
            await using FileStream fileStream = new(Path.Combine(folder, file.Key), FileMode.Create);
            await fileStream.WriteAsync(fileBytes);
            fileStream.Close();
        }
        return Ok();
    }

    [HttpDelete, Route("[action]")]
    public async Task<IActionResult> DeleteFiles([FromQuery] string path, [FromBody] string[] files)
    {
        await Task.Yield();
        var folder = FileFolder(path, files);
        if (folder is null) return BadRequest("Недопустимый путь к файлу.");
        if (!Directory.Exists(folder)) return Ok();
        foreach (var file in files)
        {
            System.IO.File.Delete(Path.Combine(folder, file));
        }
        return Ok();
    }

    private string? FileFolder(string path, IEnumerable<string> names)
    {
        if (Path.IsPathRooted(path) || names.Any(name => string.IsNullOrWhiteSpace(name) ||
            name is "." or ".." || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)) return null;
        var root = Path.GetFullPath(_basePath);
        var folder = Path.GetFullPath(path, root);
        var relative = Path.GetRelativePath(root, folder);
        var first = relative.Split(Path.DirectorySeparatorChar)[0];
        return Path.IsPathRooted(relative) || first == ".." || first.Equals("it_systems", StringComparison.OrdinalIgnoreCase) ? null : folder;
    }
}
