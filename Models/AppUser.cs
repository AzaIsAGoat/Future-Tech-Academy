using Newtonsoft.Json;

namespace FutureTech.Models
{
    public class AppUser
    {
        [JsonProperty("id")]
        public string Id { get; set; } = Guid.NewGuid().ToString();

        [JsonProperty("email")]
        public string Email { get; set; }

        [JsonProperty("displayName")]
        public string DisplayName { get; set; }

        [JsonProperty("role")]
        public string Role { get; set; } = "Viewer";

        [JsonProperty("passwordHash")]
        public string? PasswordHash { get; set; }

        [JsonProperty("isLocalAccount")]
        public bool IsLocalAccount { get; set; } = false;

        [JsonProperty("isActive")]
        public bool IsActive { get; set; } = true;

        [JsonProperty("createdOn")]
        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;
    }

}
