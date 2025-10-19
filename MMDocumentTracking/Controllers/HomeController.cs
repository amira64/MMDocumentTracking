using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MMDocumentTracking.Data;
using MMDocumentTracking.Models;
using Rotativa.AspNetCore;
using Rotativa.AspNetCore.Options;
using System;
using System.Diagnostics;
using System.Linq;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

namespace MMDocumentTracking.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly AppDbContext _context;

        public HomeController(ILogger<HomeController> logger, AppDbContext context)
        {
            _logger = logger;
            _context = context;
        }

        // الصفحة الرئيسية
        public IActionResult Index()
        {
            return View();
        }

        // لوحة التحكم
        public IActionResult Dashboard(string status, string ministryOrCompany, string classification, string ImportanceClassification)
        {
            var query = _context.Documents.AsQueryable();

            if (!string.IsNullOrEmpty(status))
                query = query.Where(d => d.Status == status);

            if (!string.IsNullOrEmpty(ministryOrCompany))
                query = query.Where(d => d.FromMinistryOrCompany == ministryOrCompany);

            if (!string.IsNullOrEmpty(classification))
                query = query.Where(d => d.Classification == classification);

            if (!string.IsNullOrEmpty(ImportanceClassification))
                query = query.Where(d => d.ImportanceClassification == ImportanceClassification);

            var results = query.ToList();

            var model = new DashboardViewModel
            {
                CompletedDocuments = results.Count(d => d.Status == "مكتمل"),
                CancelledDocuments = results.Count(d => d.Status == "منتهي"),
                WaitingDocuments = results.Count(d => d.Status == "قيد الإنتظار"),
                UnderProcessingDocuments = results.Count(d => d.Status == "قيد الإجراء")
            };

            ViewBag.StatusOptions = new List<string> { "منتهي", "للمتابعة", "قيد الإجراء", "توجيهات" };
            ViewBag.Ministries = _context.Documents.Select(d => d.FromMinistryOrCompany).Distinct().ToList();
            ViewBag.Classifications = new List<string> { "وارد خارجي", "صادر خارجي", "وارد داخلي", "صادر داخلي", "صادر إلى مكتب المحافظ", "وارد مكتب المحافظ" };
            ViewBag.ImportanceClasses = new List<string> { "عادي", "مهم", "سري", "سري مكتب المحافظ", "عاجل جدا", "مذكره داخلية", "مكتوم", "محدود", "ورشة/دورة/مؤتمر" };

            return View(model);
        }

        // Server-side chart generation
        private string GenerateChartImage(DashboardViewModel model)
        {
            int width = model.ChartWidth;
            int height = model.ChartHeight;

            using var bitmap = new System.Drawing.Bitmap(width, height);
            using var g = System.Drawing.Graphics.FromImage(bitmap);
            g.Clear(System.Drawing.Color.White);

            int[] values = { model.CompletedDocuments, model.CancelledDocuments, model.WaitingDocuments, model.UnderProcessingDocuments };
            string[] labels = { "مكتمل", "منتهي", "قيد الإنتظار", "قيد الإجراء" };
            System.Drawing.Color[] colors = { System.Drawing.Color.DarkGreen, System.Drawing.Color.DarkRed, System.Drawing.Color.Orange, System.Drawing.Color.SteelBlue };

            if (model.ChartType == "pie" || model.ChartType == "doughnut")
            {
                float total = values.Sum();
                float startAngle = 0f;

                for (int i = 0; i < values.Length; i++)
                {
                    float sweepAngle = (values[i] / total) * 360f;
                    using var brush = new System.Drawing.SolidBrush(colors[i]);
                    g.FillPie(brush, 0, 0, width, height, startAngle, sweepAngle);

                    startAngle += sweepAngle;
                }

                // Draw a white circle for doughnut
                if (model.ChartType == "doughnut")
                {
                    float innerSize = Math.Min(width, height) / 2.5f;
                    float x = (width - innerSize) / 2;
                    float y = (height - innerSize) / 2;
                    g.FillEllipse(System.Drawing.Brushes.White, x, y, innerSize, innerSize);
                }
            }
            else if (model.ChartType == "bar")
            {
                int barWidth = width / (values.Length * 2);
                int maxVal = values.Max();
                for (int i = 0; i < values.Length; i++)
                {
                    int barHeight = (int)((values[i] / (double)maxVal) * (height - 50));
                    using var brush = new System.Drawing.SolidBrush(colors[i]);
                    g.FillRectangle(brush, i * barWidth * 2 + barWidth / 2, height - barHeight - 20, barWidth, barHeight);
                    g.DrawString(values[i].ToString(), new System.Drawing.Font("Arial", 10), System.Drawing.Brushes.Black, i * barWidth * 2 + barWidth / 2, height - barHeight - 35);
                    g.DrawString(labels[i], new System.Drawing.Font("Arial", 10), System.Drawing.Brushes.Black, i * barWidth * 2 + barWidth / 2, height - 15);
                }
            }

            using var ms = new System.IO.MemoryStream();
            bitmap.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
            return "data:image/png;base64," + Convert.ToBase64String(ms.ToArray());
        }



        // Export PDF with chart

        [HttpPost]
        public IActionResult ExportPdfWithChart(DashboardViewModel model)
        {
            model.ChartImageBase64 = GenerateChartImage(model);

            return new ViewAsPdf("DashboardPdfWithChart", model)
            {
                FileName = "Dashboard.pdf",
                PageSize = Rotativa.AspNetCore.Options.Size.A4,
                PageOrientation = Rotativa.AspNetCore.Options.Orientation.Landscape
            };
        }


        // عرض المستندات حسب الحالة
        public IActionResult FilteredDocuments(string status)
        {
            var documents = _context.Documents
                .Where(d => d.Status == status)
                .ToList();

            ViewBag.Status = status;
            return View(documents);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            });
        }

        // تغيير اللغة
        [HttpGet]
        public IActionResult SetLanguage(string culture, string returnUrl = null)
        {
            if (!string.IsNullOrEmpty(culture))
            {
                Response.Cookies.Append(
                    CookieRequestCultureProvider.DefaultCookieName,
                    CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(culture)),
                    new Microsoft.AspNetCore.Http.CookieOptions
                    {
                        Expires = DateTimeOffset.UtcNow.AddYears(1),
                        IsEssential = true,
                        SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Lax
                    }
                );
            }

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }

            return RedirectToAction("Index");
        }
    }
}
