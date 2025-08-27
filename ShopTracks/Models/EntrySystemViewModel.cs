using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace ShopTracks.Models
{
    public class EntrySystemViewModel
    {
        [Required(ErrorMessage = "Product is required")]
        [Display(Name = "Product")]
        public int ProductID { get; set; }

        [Required(ErrorMessage = "Subproduct is required")]
        [Display(Name = "Subproduct")]
        public int SubProductID { get; set; }

        [Required(ErrorMessage = "Purchase price is required")]
        [Display(Name = "Purchase Price")]
        public decimal PurchasePrice { get; set; }

        [Required(ErrorMessage = "Selling price is required")]
        [Display(Name = "Selling Price")]
        public decimal SellingPrice { get; set; }
    }

}