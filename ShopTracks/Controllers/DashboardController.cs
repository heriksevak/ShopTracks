using System;
using System.Collections.Generic;
using System.Linq;
using System.Data.Entity;
using System.Web;
using System.Web.Mvc;
using ShopTracks.Models;
using System.Net;

namespace ShopTracks.Controllers
{
    public class DashboardController : Controller
    {
        private readonly ShopTrackDatabaseEntities _dbContext = new ShopTrackDatabaseEntities();

        // GET: Dashboard
        public ActionResult Index()
        {
            // Fetch data from your database
            List<tblEntrySystem> entries = _dbContext.tblEntrySystems.ToList();

            // Group data by day of the week and sum the sales and profit
            var weeklyData = entries
                .GroupBy(e => e.CreatedDate.DayOfWeek)
                .Select(g => new
                {
                    DayOfWeek = g.Key,
                    TotalSales = g.Sum(e => e.SellingPrice ?? 0),
                    TotalProfit = g.Sum(e => (e.SellingPrice ?? 0) - (e.PurchasePrice ?? 0))
                })
                .OrderBy(d => d.DayOfWeek)
                .ToList();

            // Prepare data for chart rendering
            var daysOfWeek = Enum.GetValues(typeof(DayOfWeek)).Cast<DayOfWeek>().ToList();
            var salesDataByDayOfWeek = daysOfWeek.Select(day =>
            {
                var salesForDay = weeklyData.FirstOrDefault(d => d.DayOfWeek == day);
                return salesForDay != null ? salesForDay.TotalSales : 0;
            }).ToList();

            var profitDataByDayOfWeek = daysOfWeek.Select(day =>
            {
                var profitForDay = weeklyData.FirstOrDefault(d => d.DayOfWeek == day);
                return profitForDay != null ? profitForDay.TotalProfit : 0;
            }).ToList();

            // Pass data to the view
            ViewBag.DaysOfWeek = daysOfWeek.Select(day => day.ToString().Substring(0, 3)).ToList(); // Abbreviated day names
            ViewBag.SalesData = salesDataByDayOfWeek;
            ViewBag.ProfitData = profitDataByDayOfWeek;
            return View();
        }

        // GET: Dashboard/SameGlass
        public ActionResult SameGlass()
        {
            return View();
        }

        // GET: Dashboard/SameCover
        public ActionResult SameCover()
        {
            return View();
        }

        // GET: Dashboard/AcessoriesAvailable
        public ActionResult AcessoriesAvailable()
        {
            return View();
        }

        // GET: Dashboard/SalesHistory
        public ActionResult SalesHistory(DateTime? selectedDate, int page = 1)
        {
            // If selectedDate is null, default to today's date
            selectedDate = selectedDate ?? DateTime.Today;

            // Extract the date part of the selectedDate
            DateTime selectedDateOnly = selectedDate.Value.Date;

            // Calculate the end date by adding one day to the selectedDate
            DateTime endDate = selectedDateOnly.AddDays(1);

            // Fetch sales entries for the selected date from the database
            var salesEntries = _dbContext.tblEntrySystems
                                 .Include(e => e.Product) // Correct usage of lambda expression
                                 .Include(e => e.SubProduct)
                                 .Where(e => e.CreatedDate >= selectedDateOnly && e.CreatedDate < endDate)
                                 .OrderByDescending(e => e.CreatedDate)
                                 .Skip((page - 1) * 10)
                                 .Take(10)
                                 .ToList();



            // Count total number of entries for pagination
            int totalEntries = _dbContext.tblEntrySystems
                                    .Count(e => e.CreatedDate >= selectedDateOnly && e.CreatedDate < endDate);

            // Pass the selected date, sales entry list, and total number of entries to the view
            ViewBag.SelectedDate = selectedDate;
            ViewBag.PageNumber = page;
            ViewBag.TotalEntries = totalEntries;
            return View(salesEntries);
        }





        // GET: Dashboard/PendingPayment
        public ActionResult PendingAmount()
        {
            return View();
        }

        public ActionResult PendingAmountView()
        {
            // Retrieve the pending payment data from the database
            var pendingPayments = _dbContext.PendingPayments.ToList();

            // Pass the pending payment data to the view
            return View(pendingPayments);
        }


        public ActionResult EntryHistory(int page = 1, int pageSize = 10)
        {
            var entrySystems = _dbContext.tblEntrySystems
                .Include(e => e.Product)
                .Include(e => e.SubProduct)
                .OrderByDescending(e => e.CreatedDate)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            decimal totalPurchasePrice = entrySystems.Sum(e => e.PurchasePrice ?? 0);
            decimal totalSellingPrice = entrySystems.Sum(e => e.SellingPrice ?? 0);
            decimal totalProfit = totalSellingPrice - totalPurchasePrice;

            int totalEntries = _dbContext.tblEntrySystems.Count();

            ViewBag.TotalPages = (int)Math.Ceiling((double)totalEntries / pageSize);
            ViewBag.PageNumber = page;
            ViewBag.TotalPurchasePrice = totalPurchasePrice;
            ViewBag.TotalSellingPrice = totalSellingPrice;
            ViewBag.TotalProfit = totalProfit;

            return View(entrySystems);
        }





        public ActionResult EntrySystemNow()
        {
            var products = _dbContext.Products.ToList();
            ViewBag.Products = new SelectList(products, "ProductID", "ProductName");
            return View(new tblEntrySystem());
        }

        [HttpPost]
        public ActionResult EntrySystemNow(tblEntrySystem model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    // Set the current date and time for the CreatedDate property
                    model.CreatedDate = DateTime.Now;

                    // Add your logic to save the model to the database
                    using (var dbContext = new ShopTrackDatabaseEntities()) // Replace YourDbContext with your actual DbContext class
                    {
                        // Add the model to the appropriate DbSet
                        dbContext.tblEntrySystems.Add(model);

                        // Retrieve the subproduct and decrement its quantity
                        var subProduct = dbContext.SubProducts.FirstOrDefault(p => p.SubProductID == model.SubProductID);
                        if (subProduct != null)
                        {
                            if (subProduct.Quantity > 0) // Check if quantity is greater than 0 before decrementing
                            {
                                subProduct.Quantity--; // Decrement the quantity
                                dbContext.SaveChanges();
                            }
                            else
                            {
                                // Quantity cannot be less than 0, so set it to 0
                                subProduct.Quantity = 0;
                            }
                        }

                        // Save changes to the database
                        dbContext.SaveChanges();
                    }

                    // Redirect to a success page or do further processing
                    return RedirectToAction("EntrySystemNow");
                }
                catch (Exception ex)
                {
                    // Handle exception if necessary
                    ModelState.AddModelError("", "An error occurred while saving the entry. Please try again later.");
                    // Log the exception for debugging purposes
                    // Logger.Log(ex);
                }
            }
            else
            {
                // If ModelState is not valid, simply reload products without changing subproducts
                var products = _dbContext.Products.ToList();
                ViewBag.Products = new SelectList(products, "ProductID", "ProductName");
            }

            // Ensure to pass a model object to the view
            return View(model);
        }




        [HttpPost]
        public ActionResult GetSubProducts(int productId)
        {
            var subProducts = _dbContext.SubProducts
                                .Where(s => s.ProductID == productId)
                                .Select(s => new SelectListItem
                                {
                                    Value = s.SubProductID.ToString(),
                                    Text = s.SubProductName
                                })
                                .ToList();

            return Json(subProducts);
        }


        public ActionResult Add()
        {
            return View();
        }

        // POST: Products/Add
        [HttpPost]
        public ActionResult Add(ProductSubProductViewModel model)
        {
            if (ModelState.IsValid)
            {
                // Check if the product already exists
                var existingProduct = _dbContext.Products.FirstOrDefault(p => p.ProductName == model.ProductName);

                if (existingProduct != null)
                {
                    // Product already exists, use existing product ID
                    var subProduct = new SubProduct
                    {
                        SubProductName = model.SubProductName,
                        Quantity = model.Quantity,
                        ProductID = existingProduct.ProductID
                    };

                    // Add subProduct to database
                    _dbContext.SubProducts.Add(subProduct);
                    _dbContext.SaveChanges(); // Save changes

                    // Redirect to a success page or return a success message
                    return RedirectToAction("Add");
                }
                else
                {
                    // Product doesn't exist, create a new product
                    var product = new Product
                    {
                        ProductName = model.ProductName
                    };

                    // Add product to database
                    _dbContext.Products.Add(product);
                    _dbContext.SaveChanges(); // Save changes to generate ProductID

                    // Create SubProduct entity
                    var subProduct = new SubProduct
                    {
                        SubProductName = model.SubProductName,
                        Quantity = model.Quantity,
                        ProductID = product.ProductID // Use the generated ProductID
                    };

                    // Add subProduct to database
                    _dbContext.SubProducts.Add(subProduct);
                    _dbContext.SaveChanges(); // Save changes

                    // Redirect to a success page or return a success message
                    return RedirectToAction("Add");
                }
            }

            // If model state is not valid, return the view with validation errors
            return View(model);
        }

        public ActionResult AvailableStocks(string searchTerm = "", int page = 1, int pageSize = 10)
        {
            IQueryable<SubProduct> subProductsQuery = _dbContext.SubProducts.OrderBy(s => s.SubProductID);

            if (!string.IsNullOrEmpty(searchTerm))
            {
                searchTerm = searchTerm.ToLower();
                subProductsQuery = subProductsQuery.Where(s =>
                    s.SubProductName.ToLower().Contains(searchTerm) ||
                    s.Product.ProductName.ToLower().Contains(searchTerm));
            }

            // Order the subProducts by Quantity in ascending order
            subProductsQuery = subProductsQuery.OrderBy(s => s.Quantity);

            var totalRecords = subProductsQuery.Count();
            var totalPages = (int)Math.Ceiling(totalRecords / (double)pageSize);

            var subProducts = subProductsQuery
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            ViewBag.SubProducts = subProducts;
            ViewBag.TotalPages = totalPages;
            ViewBag.CurrentPage = page;
            ViewBag.SearchTerm = searchTerm;

            return View();
        }

        [HttpGet]
        public ActionResult SalesAndProfitGraph()
        {
            return View();
        }

        [HttpGet]
        public ActionResult PendingMoney()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult PendingMoney(PendingPayment model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    // Map the view model to the database model
                    var pendingPayment = new PendingPayment
                    {
                        CustomerName = model.CustomerName,
                        Amount = model.Amount,
                        DueDate = model.DueDate,
                        Status = model.Status,
                        PaymentMethod = model.PaymentMethod,
                        Notes = model.Notes
                    };

                    // Add the pending payment to the database
                    _dbContext.PendingPayments.Add(pendingPayment);
                    _dbContext.SaveChanges();

                    // Redirect to a success page or take appropriate action
                    return RedirectToAction("PendingMoney", "Dashboard");
                }
                catch (Exception ex)
                {
                    // Log the exception
                    ModelState.AddModelError("", "An error occurred while processing your request.");
                }
            }

            // If ModelState is not valid, return the form with validation errors
            return View(model);
        }



        public ActionResult EditPendingPayment(int id)
        {
            // Retrieve the pending payment from the database based on the ID
            var pendingPayment = _dbContext.PendingPayments.Find(id);

            if (pendingPayment == null)
            {
                return HttpNotFound(); // Or handle the case where the entity is not found
            }

            // Map the database model to the view model
            var model = new PendingPayment
            {
                PaymentID = pendingPayment.PaymentID,
                CustomerName = pendingPayment.CustomerName,
                Amount = pendingPayment.Amount,
                DueDate = pendingPayment.DueDate,
                Status = pendingPayment.Status,
                PaymentMethod = pendingPayment.PaymentMethod,
                Notes = pendingPayment.Notes
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult EditPendingPayment(PendingPayment model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    // Retrieve the existing pending payment from the database
                    var pendingPayment = _dbContext.PendingPayments.Find(model.PaymentID);

                    if (pendingPayment == null)
                    {
                        return HttpNotFound(); // Or handle the case where the entity is not found
                    }

                    // Update the pending payment entity with the edited values
                    pendingPayment.CustomerName = model.CustomerName;
                    pendingPayment.Amount = model.Amount;
                    pendingPayment.DueDate = model.DueDate;
                    pendingPayment.Status = model.Status;
                    pendingPayment.PaymentMethod = model.PaymentMethod;
                    pendingPayment.Notes = model.Notes;

                    // Save the changes to the database
                    _dbContext.SaveChanges();

                    // Redirect to a success page or take appropriate action
                    return RedirectToAction("PendingAmountView", "Dashboard");
                }
                catch (Exception ex)
                {
                    // Log the exception
                    ModelState.AddModelError("", "An error occurred while processing your request.");
                }
            }

            // If ModelState is not valid, return the form with validation errors
            return View(model);
        }



        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _dbContext.Dispose();
            }
            base.Dispose(disposing);
        }

        [HttpGet]
        public ActionResult CompanyMoney()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CompanyMoney(CompanyPayment model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    // Map the view model to the database model
                    var companyPayment = new CompanyPayment
                    {
                        CompanyName = model.CompanyName,
                        Amount = model.Amount,
                        DueDate = model.DueDate,
                        Status = model.Status,
                        PaymentMethod = model.PaymentMethod,
                        Notes = model.Notes
                    };

                    // Add the pending payment to the database
                    _dbContext.CompanyPayments.Add(companyPayment);
                    _dbContext.SaveChanges();

                    // Redirect to a success page or take appropriate action
                    return RedirectToAction("CompanyMoney", "Dashboard");
                }
                catch (Exception ex)
                {
                    // Log the exception
                    ModelState.AddModelError("", "An error occurred while processing your request.");
                }
            }

            // If ModelState is not valid, return the form with validation errors
            return View(model);
        }

        public ActionResult PendingCompanyMoneyView()
        {
            // Retrieve the pending payment data from the database
            var companyPayments = _dbContext.CompanyPayments.ToList();

            // Pass the pending payment data to the view
            return View(companyPayments);
        }

        public ActionResult EditCompnanyMoney(int id)
        {
            // Retrieve the pending payment from the database based on the ID
            var companyPayment = _dbContext.CompanyPayments.Find(id);

            if (companyPayment == null)
            {
                return HttpNotFound(); // Or handle the case where the entity is not found
            }

            // Map the database model to the view model
            var model = new CompanyPayment
            {
                PaymentID = companyPayment.PaymentID,
                CompanyName = companyPayment.CompanyName,
                Amount = companyPayment.Amount,
                DueDate = companyPayment.DueDate,
                Status = companyPayment.Status,
                PaymentMethod = companyPayment.PaymentMethod,
                Notes = companyPayment.Notes
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult EditCompnanyMoney(CompanyPayment model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    // Retrieve the existing pending payment from the database
                    var companyPayment = _dbContext.CompanyPayments.Find(model.PaymentID);

                    if (companyPayment == null)
                    {
                        return HttpNotFound(); // Or handle the case where the entity is not found
                    }

                    // Update the pending payment entity with the edited values
                    companyPayment.CompanyName = model.CompanyName;
                    companyPayment.Amount = model.Amount;
                    companyPayment.DueDate = model.DueDate;
                    companyPayment.Status = model.Status;
                    companyPayment.PaymentMethod = model.PaymentMethod;
                    companyPayment.Notes = model.Notes;

                    // Save the changes to the database
                    _dbContext.SaveChanges();

                    // Redirect to a success page or take appropriate action
                    return RedirectToAction("PendingCompanyMoneyView", "Dashboard");
                }
                catch (Exception ex)
                {
                    // Log the exception
                    ModelState.AddModelError("", "An error occurred while processing your request.");
                }
            }

            // If ModelState is not valid, return the form with validation errors
            return View(model);
        }




    }






}

