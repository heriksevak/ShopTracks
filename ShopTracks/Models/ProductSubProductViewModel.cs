using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace ShopTracks.Models
{
    public class ProductSubProductViewModel
    {
        [Required]
        [Display(Name = "Product Name")]
        public string ProductName { get; set; }

        [Required]
        [Display(Name = "SubProduct Name")]
        public string SubProductName { get; set; }

        [Required]
        [Display(Name = "Quantity")]
        public int Quantity { get; set; }

        // Add a property to hold the list of entered products and subproducts
        public List<ProductSubProductViewModel> EnteredProducts { get; set; }
    }
}