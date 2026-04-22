using Newtonsoft.Json;
using System.ComponentModel.DataAnnotations;

namespace FutureTech.Models
{
    public class Student
    {
        [JsonProperty("id")]
        public string Id { get; set; } = Guid.NewGuid().ToString();

        [JsonProperty("firstName")]
        [Required(ErrorMessage = "First name is required.")]
        public string FirstName { get; set; } = null!;

        [JsonProperty("lastName")]
        [Required(ErrorMessage = "Last name is required.")]
        public string LastName { get; set; } = null!;

        [JsonProperty("email")]
        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Invalid email format.")]
        public string Email { get; set; } = null!;

        [JsonProperty("mobileNumber")]
        [Required(ErrorMessage = "Mobile number is required.")]
        public string MobileNumber { get; set; } = null!;

        [JsonProperty("enrolmentStatus")]
        [Required(ErrorMessage = "Enrolment status is required.")]
        public string EnrolmentStatus { get; set; } = null!;

        [JsonProperty("profileImageUrl", NullValueHandling = NullValueHandling.Ignore)]
        public string? ProfileImageUrl { get; set; } = null;

        [JsonProperty("isDeleted")]
        public bool IsDeleted { get; set; } = false;

        [Newtonsoft.Json.JsonIgnore]
        public IFormFile ProfileImage { get; set; } = null!;
    }
}
