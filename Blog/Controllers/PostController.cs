using Blog.Data;
using Blog.Models;
using Blog.Models.ViewModel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;

namespace Blog.Controllers
{
    public class PostController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _webHostEnvironment;
        private readonly string[] _allowExtensions = { ".jpg", ".jpeg", ".png" };
        public PostController(ApplicationDbContext context, IWebHostEnvironment webHostEnvironment)
        {
            _context = context;
            _webHostEnvironment = webHostEnvironment;
        }
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Index(int? categoryId)
        {
            var posts = _context.Posts.Include(p => p.Category).AsQueryable();
            if (categoryId.HasValue)
            {
                posts = posts.Where(p => p.CategoryId == categoryId.Value);
            }
            posts.ToList();
            ViewBag.Categories = _context.Categories.ToList();
            return View("Index", posts);
        }
        [HttpGet]
        [Authorize(Roles ="Admin")]
        public IActionResult Create()
        {
            var postviewmodel = new PostViewModel();
            postviewmodel.Categories = _context.Categories.Select(c =>
                new SelectListItem
                {
                    Text = c.Name,
                    Value = c.Id.ToString()
                }
            );
            return View("Create", postviewmodel);
        }
        [HttpPost]
        [Authorize(Roles = "Admin")]

        public async Task<IActionResult> Create(PostViewModel model)
        {
            if (ModelState.IsValid)
            {
                var inputFile = Path.GetExtension(model.FeatureImage.FileName).ToLower();
                bool isValid = _allowExtensions.Contains(inputFile);
                if (!isValid)
                {
                    ModelState.AddModelError("FeatureImage", "Only .jpg, .jpeg, .png files are allowed.");
                    return View(model);
                }
                model.Post.FeatureImagePath = await UploadFileToFolderAsync(model.FeatureImage);
                model.Post.PublishedDate = DateTime.Now;
                await _context.AddAsync(model.Post);
                await _context.SaveChangesAsync();
                return RedirectToAction("Index");
            }
            model.Categories = _context.Categories.Select(c =>
                new SelectListItem
                {
                    Text = c.Name,
                    Value = c.Id.ToString()
                }
            );
            return View(model);
        }
        [HttpGet]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null || id == 0)
            {
                return NotFound();
            }
            var post = _context.Posts.Include(p => p.Category).Include(p => p.Comments).FirstOrDefault(p => p.Id == id);
            if (post == null)
            {
                return NotFound();
            }
            return View("Details", post);
        }
        [Authorize]
        public JsonResult AddComment([FromBody] Comment comment)
        {
            comment.CommentDate = DateTime.Now;
            _context.Comments.Add(comment);
            _context.SaveChanges();
            return Json(new
            {
                username = comment.UserName,
                commentDate = comment.CommentDate.ToString("yyyy-MM-dd HH:mm"),
                content = comment.Content
            });
        }
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null || id == 0)
            {
                return NotFound();
            }
            var postFromDb = await _context.Posts.FirstOrDefaultAsync(p => p.Id == id);
            if (postFromDb == null)
            {
                return NotFound();
            }
            EditPostViewModel editPostViewModel = new EditPostViewModel
            {
                Post = postFromDb,
                Categories = _context.Categories.Select(c =>
                    new SelectListItem
                    {
                        Text = c.Name,
                        Value = c.Id.ToString()
                    }
                ).ToList()
            };
            return View(editPostViewModel);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(EditPostViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }
            var postFromDb = await _context.Posts.AsNoTracking().FirstOrDefaultAsync(p => p.Id == model.Post.Id);
            if (postFromDb == null)
            {
                return NotFound();
            }
            if (model.FeatureImage != null)
            {
                var inputFile = Path.GetExtension(model.FeatureImage.FileName).ToLower();
                bool isValid = _allowExtensions.Contains(inputFile);
                if (!isValid)
                {
                    ModelState.AddModelError("FeatureImage", "Only .jpg, .jpeg, .png files are allowed.");
                    return View(model);
                }
                var existingFilePath = Path.Combine(_webHostEnvironment.WebRootPath, "images/posts", Path.GetFileName(postFromDb.FeatureImagePath));
                if (System.IO.File.Exists(existingFilePath))
                {
                    System.IO.File.Delete(existingFilePath);
                }
                model.Post.FeatureImagePath = await UploadFileToFolderAsync(model.FeatureImage);
            }
            else
            {
                model.Post.FeatureImagePath = postFromDb.FeatureImagePath;
            }
            _context.Posts.Update(model.Post);
            await _context.SaveChangesAsync();
            return RedirectToAction("Index");
        }
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null || id == 0)
            {
                return NotFound();
            }
            var postFromDb = await _context.Posts.FirstOrDefaultAsync(p => p.Id == id);
            if (postFromDb == null)
            {
                return NotFound();
            }
            return View("Delete",postFromDb);
        }
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteConfirm(int? id)
        {
            if (id == null || id == 0)
            {
                return NotFound();
            }
            var postFromDb = await _context.Posts.FirstOrDefaultAsync(p => p.Id == id);
            if (postFromDb == null)
            {
                return NotFound();
            }
            var existingFilePath = Path.Combine(_webHostEnvironment.WebRootPath, "images/posts", Path.GetFileName(postFromDb.FeatureImagePath));
            if (System.IO.File.Exists(existingFilePath))
            {
                System.IO.File.Delete(existingFilePath);
            }
            _context.Posts.Remove(postFromDb);
            await _context.SaveChangesAsync();
            return RedirectToAction("Index");
        }
        private async Task<string> UploadFileToFolderAsync(IFormFile featureImage)
        {
            var inputFileExtension = Path.GetExtension(featureImage.FileName);
            var fileName = $"{Guid.NewGuid()}{inputFileExtension}";
            var wwwrootPath = _webHostEnvironment.WebRootPath;
            var imagesFolderPath = Path.Combine(wwwrootPath, "images", "posts");
            if (!Directory.Exists(imagesFolderPath))
            {
                Directory.CreateDirectory(imagesFolderPath);
            }
            var filePath = Path.Combine(imagesFolderPath, fileName);
            try
            {
                await using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    await featureImage.CopyToAsync(fileStream);
                }
            }
            catch (Exception ex)
            {
                return "Error Uploading Images" + ex.Message;
            }
            return "/images/posts/" + fileName;
        }
    }
}
