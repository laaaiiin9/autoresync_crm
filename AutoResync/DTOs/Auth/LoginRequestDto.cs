namespace AutoResync.DTOs.Auth
{
    public sealed class LoginRequestDto
    {
        public string Email { get; set; }
        public string Password { get; set; }
        public bool RememberMe { get; set; }
        public string DeviceName { get; set; }
    }
}
