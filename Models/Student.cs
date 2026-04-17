using Newtonsoft.Json;

namespace FutureTech.Models
{
    public class Student
    {
        [JsonProperty("id")]
        public string Id { get; set; } = Guid.NewGuid().ToString();

        [JsonProperty("firstName")]
        public string FirstName { get; set; }

        [JsonProperty("lastName")]
        public string LastName { get; set; }

        [JsonProperty("email")]
        public string Email { get; set; }

        [JsonProperty("mobileNumber")]
        public string MobileNumber { get; set; }

        [JsonProperty("enrolmentStatus")]
        public string EnrolmentStatus { get; set; } // "Active" or "Inactive"
                                                    // NOT required - optional profile image URL
        [JsonProperty("profileImageUrl", NullValueHandling = NullValueHandling.Ignore)]
        public string? ProfileImageUrl { get; set; }

        [JsonProperty("isDeleted")]
        public bool IsDeleted { get; set; } = false;

        // NOT stored in Cosmos DB - only used for form file upload
        [Newtonsoft.Json.JsonIgnore]
        public IFormFile ProfileImage { get; set; }
    }
}
