namespace Back.Models.PassWork;

public class LoginData
{
    public string Token { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
    public int TokenTtl { get; set; }
    public int RefreshTokenTtl { get; set; }
    public long TokenExpiredAt { get; set; }
    public long RefreshTokenExpiredAt { get; set; }
}