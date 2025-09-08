using Microsoft.AspNetCore.Mvc;
using MvcTranslatorDemo.Services;

namespace MvcTranslatorDemo.Controllers
{
    public class ChatController : Controller
    {
        private readonly AoaiService _aoai;

        public ChatController(AoaiService aoai) => _aoai = aoai;

        public IActionResult Index() => View();

        [HttpPost]
        public async Task<IActionResult> TranslateFromPartner(string text, string sourceLang)
        {
            if (string.IsNullOrWhiteSpace(text)) return BadRequest("text is required");
            if (string.IsNullOrWhiteSpace(sourceLang)) sourceLang = "原語言";
            var chinese = await _aoai.TranslateToChineseAsync(text, sourceLang);
            return Json(new { original = text, chinese });
        }

        [HttpPost]
        public async Task<IActionResult> TranslateFromMe(string text, string targetLang)
        {
            if (string.IsNullOrWhiteSpace(text)) return BadRequest("text is required");
            if (string.IsNullOrWhiteSpace(targetLang)) targetLang = "English";
            var partner = await _aoai.TranslateFromChineseAsync(text, targetLang);
            return Json(new { chinese = text, partner });
        }

        [HttpPost]
        [RequestSizeLimit(50_000_000)]
        public async Task<IActionResult> TranscribeFromPartner(IFormFile audio)
        {
            if (audio == null || audio.Length == 0)
                return BadRequest("請提供音檔 (wav/mp3)");

            using var ms = new MemoryStream();
            await audio.CopyToAsync(ms);

            var tr = await _aoai.TranscribeAsync(ms.ToArray(), audio.FileName);
            var langName = AoaiService.HumanizeLang(tr.Language);      // 例如 "English" / "Japanese" / "Chinese"

            // 如果偵測為 zh，可直接要求模型「統一為繁體」
            var sourceLabel = string.IsNullOrEmpty(langName) ? "原語言" : langName;
            var chinese = await _aoai.TranslateToChineseAsync(tr.Text, sourceLabel);

            return Json(new { original = tr.Text, chinese, lang = langName, langCode = tr.Language });
        }

    }
}
