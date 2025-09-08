using Microsoft.AspNetCore.Mvc;
using MvcTranslatorDemo.Services;

namespace MvcTranslatorDemo.Controllers
{
    public class ChatController : Controller
    {
        private readonly AoaiService _aoai;

        public ChatController(AoaiService aoai)
        {
            _aoai = aoai;
        }

        public IActionResult Index() => View();

        // 對方講外語 -> 翻成繁中給你
        [HttpPost]
        public async Task<IActionResult> TranslateFromPartner(string text, string sourceLang)
        {
            if (string.IsNullOrWhiteSpace(text)) return BadRequest("text is required");
            if (string.IsNullOrWhiteSpace(sourceLang)) sourceLang = "原語言";

            var chinese = await _aoai.TranslateToChineseAsync(text, sourceLang);
            return Json(new { original = text, chinese });
        }

        // 你講繁中 -> 翻成對方語言
        [HttpPost]
        public async Task<IActionResult> TranslateFromMe(string text, string targetLang)
        {
            if (string.IsNullOrWhiteSpace(text)) return BadRequest("text is required");
            if (string.IsNullOrWhiteSpace(targetLang)) targetLang = "English";

            var partner = await _aoai.TranslateFromChineseAsync(text, targetLang);
            return Json(new { chinese = text, partner });
        }
    }
}
