using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web.Mvc;
using ShopTracks.Models;

namespace ShopTracks.Controllers
{
    public class RegistrationController : Controller
    {
        private readonly ShopTrackDatabaseEntities _dbContext = new ShopTrackDatabaseEntities();

        // GET: /Registration/
        public ActionResult Index()
        {
            return View();
        }

        [HttpPost]
        public ActionResult Register(UserAccount user)
        {
            // Validate shop name to allow only alphabets
            if (!string.IsNullOrEmpty(user.ShopName) && !Regex.IsMatch(user.ShopName, "^[a-zA-Z ]+$"))
            {
                ModelState.AddModelError("ShopName", "Shop name should contain only alphabets.");
            }

            // Validate email format
            if (!IsValidEmail(user.EmailAddress))
            {
                ModelState.AddModelError("EmailAddress", "Please enter a valid email address.");
            }

            // Check if password and confirm password match
            if (user.Password != user.ConfirmPassword)
            {
                ModelState.AddModelError("ConfirmPassword", "Password and confirm password do not match.");
            }

            if (!ModelState.IsValid)
            {
                // If ModelState is not valid, return to the registration form
                return View("Index", user);
            }

            try
            {
                // Save user data to the database using ShopTrackDatabaseEntities
                _dbContext.UserAccounts.Add(user);
                _dbContext.SaveChanges();

                // Redirect to a success page or any other desired action
                return RedirectToAction("Index", "Login");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "An error occurred while registering. Please try again later.");
                // Log the exception for debugging purposes
                return View("Index", user);
            }
        }

        // Helper method to validate email format
        private bool IsValidEmail(string email)
        {
            try
            {
                var addr = new System.Net.Mail.MailAddress(email);
                return addr.Address == email;
            }
            catch
            {
                return false;
            }
        }
    }
}
