using System;
using System.Linq;
using System.Web.Mvc;
using ShopTracks.Models;

namespace ShopTracks.Controllers
{
    public class LoginController : Controller
    {
        private readonly ShopTrackDatabaseEntities _dbContext = new ShopTrackDatabaseEntities();

        // GET: /Login/
        public ActionResult Index()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Login(UserAccount user)
        {
            if (ModelState.IsValid)
            {
                var userInDb = _dbContext.UserAccounts.FirstOrDefault(u => u.EmailAddress == user.EmailAddress);

                if (userInDb != null && userInDb.Password == user.Password)
                {
                    // Perform a case-sensitive comparison
                    if (string.Equals(userInDb.Password, user.Password, StringComparison.Ordinal))
                    {
                        Session["UserId"] = userInDb.UserID;
                        return RedirectToAction("Index", "Dashboard");
                    }
                }
            }

            ModelState.AddModelError("Password", "Invalid email or password.");
            return View("Index");
        }
    }
}
