using Microsoft.Azure.Cosmos;
using FutureTech.Models;

namespace FutureTech.Services
{
    public class UserService
    {
        private readonly Container _container;

        public UserService(IConfiguration configuration)
        {
            var config = configuration.GetSection("CosmosDb");
            var client = new CosmosClient(
                config["AccountEndpoint"], config["AccountKey"]);
            var database = client.GetDatabase(config["DatabaseName"]);
            _container = database.GetContainer(config["UsersContainerName"]);
        }

        public virtual async Task<AppUser> GetUserByEmailAsync(string email)
        {
            var query = new QueryDefinition(
                "SELECT * FROM c WHERE LOWER(c.email) = @email AND c.isActive = true")
                .WithParameter("@email", email.ToLower());

            var iterator = _container.GetItemQueryIterator<AppUser>(query);
            while (iterator.HasMoreResults)
            {
                var response = await iterator.ReadNextAsync();
                var user = response.FirstOrDefault();
                if (user != null) return user;
            }
            return null;
        }

        public virtual async Task<AppUser> GetUserByIdAsync(string id)
        {
            try
            {
                var response = await _container.ReadItemAsync<AppUser>(
                    id, new PartitionKey(id));
                return response.Resource;
            }
            catch (CosmosException ex)
                when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                return null;
            }
        }

        public virtual async Task<List<AppUser>> GetAllUsersAsync()
        {
            var query = new QueryDefinition(
                "SELECT * FROM c ORDER BY c.createdOn DESC");
            var results = new List<AppUser>();
            var iterator = _container.GetItemQueryIterator<AppUser>(query);
            while (iterator.HasMoreResults)
            {
                var response = await iterator.ReadNextAsync();
                results.AddRange(response);
            }
            return results;
        }

        public virtual async Task<bool> AdminExistsAsync()
        {
            var query = new QueryDefinition(
                "SELECT * FROM c WHERE c.role = 'Admin' AND c.isActive = true");
            var iterator = _container.GetItemQueryIterator<AppUser>(query);
            while (iterator.HasMoreResults)
            {
                var response = await iterator.ReadNextAsync();
                if (response.Any()) return true;
            }
            return false;
        }

        public virtual async Task AddUserAsync(AppUser user)
        {
            await _container.CreateItemAsync(user, new PartitionKey(user.Id));
        }

        public virtual async Task UpdateUserAsync(AppUser user)
        {
            await _container.UpsertItemAsync(user, new PartitionKey(user.Id));
        }

        public virtual async Task<AppUser> ValidateLocalLoginAsync(
            string email, string password)
        {
            var user = await GetUserByEmailAsync(email);
            if (user == null || !user.IsLocalAccount) return null;
            if (!PasswordHelper.Verify(password, user.PasswordHash)) return null;
            return user;
        }
    }
}

