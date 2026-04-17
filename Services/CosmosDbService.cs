using Microsoft.Azure.Cosmos;
using FutureTech.Models;


namespace FutureTech.Services
{
    public class CosmosDbService
    {
        private readonly Container _container;

        public CosmosDbService(IConfiguration configuration)
        {
            var config = configuration.GetSection("CosmosDb");
            var client = new CosmosClient(config["AccountEndpoint"], config["AccountKey"]);
            var database = client.GetDatabase(config["DatabaseName"]);
            _container = database.GetContainer(config["ContainerName"]);
        }

        // Get all students (excluding soft-deleted)
        public async Task<List<Student>> GetStudentsAsync()
        {
            var query = new QueryDefinition(
                "SELECT * FROM c WHERE c.isDeleted = false");

            var results = new List<Student>();
            var iterator = _container.GetItemQueryIterator<Student>(query);

            while (iterator.HasMoreResults)
            {
                var response = await iterator.ReadNextAsync();
                results.AddRange(response);
            }
            return results;
        }

        // Get single student by ID
        public async Task<Student> GetStudentAsync(string id)
        {
            try
            {
                var response = await _container.ReadItemAsync<Student>(id, new PartitionKey(id));
                return response.Resource;
            }
            catch (CosmosException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                return null;
            }
        }

        // Search students by name or ID
        public async Task<List<Student>> SearchStudentsAsync(string searchTerm)
        {
            var query = new QueryDefinition(
                "SELECT * FROM c WHERE c.isDeleted = false AND " +
                "(CONTAINS(LOWER(c.firstName), @term) OR " +
                "CONTAINS(LOWER(c.lastName), @term) OR " +
                "CONTAINS(c.id, @term))")
                .WithParameter("@term", searchTerm.ToLower());

            var results = new List<Student>();
            var iterator = _container.GetItemQueryIterator<Student>(query);

            while (iterator.HasMoreResults)
            {
                var response = await iterator.ReadNextAsync();
                results.AddRange(response);
            }
            return results;
        }

        // Add new student
        public async Task AddStudentAsync(Student student)
        {
            await _container.CreateItemAsync(student, new PartitionKey(student.Id));
        }

        // Update existing student
        public async Task UpdateStudentAsync(Student student)
        {
            await _container.UpsertItemAsync(student, new PartitionKey(student.Id));
        }

        // Soft delete - marks as inactive
        public async Task SoftDeleteStudentAsync(string id)
        {
            var student = await GetStudentAsync(id);
            if (student != null)
            {
                student.IsDeleted = true;
                student.EnrolmentStatus = "Inactive";
                await UpdateStudentAsync(student);
            }
        }

        // Hard delete - permanently removes
        public async Task DeleteStudentAsync(string id)
        {
            await _container.DeleteItemAsync<Student>(id, new PartitionKey(id));
        }
    }
}
