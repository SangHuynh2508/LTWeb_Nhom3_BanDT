using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace ltweb_nhom3.Areas.Support.Controllers
{
    [Area("Support")]
    [Authorize(Roles = "Support,Admin")]
    public class ChatController : Controller
    {
        // GET: Support/Chat
        public IActionResult Index()
        {
            return View();
        }
    }
}
