using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FutureTech.Models;
using FutureTech.Services;

namespace FutureTech.Controllers
{
    [Authorize]
    public class StudentController : Controller
    {
        private readonly CosmosDbService _cosmosDbService;
        private readonly BlobStorageService _blobStorageService;

        public StudentController(CosmosDbService cosmosDbService, BlobStorageService blobStorageService)
        {
            _cosmosDbService = cosmosDbService;
            _blobStorageService = blobStorageService;
        }

        // GET - Student List (Dashboard)
        public async Task<IActionResult> Index(string search)
        {
            List<Student> students;

            if (!string.IsNullOrEmpty(search))
                students = await _cosmosDbService.SearchStudentsAsync(search);
            else
                students = await _cosmosDbService.GetStudentsAsync();

            // Generate SAS URLs for all profile images
            foreach (var student in students)
            {
                if (!string.IsNullOrEmpty(student.ProfileImageUrl))
                    student.ProfileImageUrl = _blobStorageService.GenerateSasUrl(student.ProfileImageUrl);
            }

            ViewBag.SearchTerm = search;
            return View(students);
        }

        // GET - Add Student Form
        // 🔒 Admin only
        [Authorize(Roles = "Admin")]
        public IActionResult Add()
        {
            return View(new Student());
        }

        // POST - Save New Student

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(Student student)
        {
            if (!ModelState.IsValid)
                return View(student);

            try
            {
                // Handle image upload
                if (student.ProfileImage != null && student.ProfileImage.Length > 0)
                {
                    var imageUrl = await _blobStorageService.UploadImageAsync(
                        student.ProfileImage, student.Id);
                    student.ProfileImageUrl = imageUrl;
                }

                await _cosmosDbService.AddStudentAsync(student);
                TempData["Success"] = "Student added successfully!";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", $"Error saving student: {ex.Message}");
                return View(student);
            }
        }

        // GET - Edit Student Form
        // 🔒 Admin only
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(string id)
        {
            var student = await _cosmosDbService.GetStudentAsync(id);
            if (student == null)
                return NotFound();

            return View(student);
        }

        // POST - Update Student
        [HttpPost]
        // 🔒 Admin only
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Student student)
        {
            if (!ModelState.IsValid)
                return View(student);

            try
            {
                // Handle new image upload if provided
                if (student.ProfileImage != null && student.ProfileImage.Length > 0)
                {
                    // Delete old image first
                    var existing = await _cosmosDbService.GetStudentAsync(student.Id);
                    if (!string.IsNullOrEmpty(existing?.ProfileImageUrl))
                        await _blobStorageService.DeleteImageAsync(existing.ProfileImageUrl);

                    // Upload new image
                    var imageUrl = await _blobStorageService.UploadImageAsync(
                        student.ProfileImage, student.Id);
                    student.ProfileImageUrl = imageUrl;
                }
                else
                {
                    // Keep existing image URL
                    var existing = await _cosmosDbService.GetStudentAsync(student.Id);
                    student.ProfileImageUrl = existing?.ProfileImageUrl;
                }

                await _cosmosDbService.UpdateStudentAsync(student);
                TempData["Success"] = "Student updated successfully!";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", $"Error updating student: {ex.Message}");
                return View(student);
            }
        }

        // POST - Soft Delete
        [HttpPost]
        // 🔒 Admin only
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SoftDelete(string id)
        {
            await _cosmosDbService.SoftDeleteStudentAsync(id);
            TempData["Success"] = "Student marked as inactive.";
            return RedirectToAction("Index");
        }

        // POST - Hard Delete
        [HttpPost]
        // 🔒 Admin only
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(string id)
        {
            try
            {
                // Delete image from blob storage first
                var student = await _cosmosDbService.GetStudentAsync(id);
                if (!string.IsNullOrEmpty(student?.ProfileImageUrl))
                    await _blobStorageService.DeleteImageAsync(student.ProfileImageUrl);

                await _cosmosDbService.DeleteStudentAsync(id);
                TempData["Success"] = "Student permanently deleted.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error deleting student: {ex.Message}";
            }

            return RedirectToAction("Index");
        }
    }
}
