namespace FutureTech.Services
{
    public class RoleService
    {
        private readonly IConfiguration _configuration;

        public RoleService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public string GetRole(string email)
        {
            if (string.IsNullOrEmpty(email)) return null;

            var adminEmails = _configuration
                .GetSection("Authorization:AdminEmails")
                .Get<List<string>>();

            var viewerEmails = _configuration
                .GetSection("Authorization:ViewerEmails")
                .Get<List<string>>();

            if (adminEmails != null && adminEmails
                .Any(e => e.Equals(email, StringComparison.OrdinalIgnoreCase)))
                return "Admin";

            if (viewerEmails != null && viewerEmails
                .Any(e => e.Equals(email, StringComparison.OrdinalIgnoreCase)))
                return "Viewer";

            return "Unauthorized";
        }

        public bool IsAdmin(string email) => GetRole(email) == "Admin";
        public bool IsViewer(string email) => GetRole(email) == "Viewer" || GetRole(email) == "Admin";
    }
}
