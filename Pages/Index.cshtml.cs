using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Newtonsoft.Json;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;

namespace Web.Pages
{
    public class IndexModel : PageModel
    {
        private HttpClient _httpClient;
        private Options _options;

        public IndexModel(HttpClient httpClient, Options options)
        {
            _httpClient = httpClient;
            _options = options;
        }

        [BindProperty]
        public List<string> ImageList { get; private set; }

        [BindProperty]
        public IFormFile Upload { get; set; }

        public async Task OnGetAsync()
        {
            var imagesUrl = _options.ApiUrl;

            string imagesJson = await _httpClient.GetStringAsync(imagesUrl);

            IEnumerable<string> imagesList = JsonConvert.DeserializeObject<IEnumerable<string>>(imagesJson);

            this.ImageList = imagesList.ToList<string>();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (Upload != null && Upload.Length > 0)
            {
                const long MaxBytes = 10L * 1024L * 1024L; // 10 MB

                if (Upload.Length > MaxBytes)
                {
                    ModelState.AddModelError("Upload", "ไฟล์ต้องมีขนาดไม่เกิน 10 MB");
                    await OnGetAsync();
                    return Page();
                }

                if (!IsImage(Upload))
                {
                    ModelState.AddModelError("Upload", "ไฟล์ที่อัปโหลดต้องเป็นรูปภาพเท่านั้น");
                    await OnGetAsync();
                    return Page();
                }

                var imagesUrl = _options.ApiUrl;

                using (var stream = Upload.OpenReadStream())
                using (var image = new StreamContent(stream))
                {
                    image.Headers.ContentType = new MediaTypeHeaderValue(Upload.ContentType ?? "application/octet-stream");
                    var response = await _httpClient.PostAsync(imagesUrl, image);
                }
            }
            return RedirectToPage("/Index");
        }

        private bool IsImage(IFormFile file)
        {
            if (file == null || file.Length < 4) return false;

            string[] allowedExt = { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp" };
            var ext = System.IO.Path.GetExtension(file.FileName)?.ToLowerInvariant();
            if (string.IsNullOrEmpty(ext) || !allowedExt.Contains(ext)) return false;

            try
            {
            using (var stream = file.OpenReadStream())
            {
                var header = new byte[12];
                int read = stream.Read(header, 0, header.Length);

                // JPEG (FF D8 FF)
                if (read >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF) return true;
                // PNG (89 50 4E 47 0D 0A 1A 0A)
                if (read >= 8 && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47) return true;
                // GIF (47 49 46 38)
                if (read >= 4 && header[0] == 0x47 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x38) return true;
                // BMP (42 4D)
                if (read >= 2 && header[0] == 0x42 && header[1] == 0x4D) return true;
                // WEBP (RIFF....WEBP)
                if (read >= 12 &&
                header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46 &&
                header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50) return true;
            }
            }
            catch
            {
            return false;
            }

            return false;
        }

        
    }
}