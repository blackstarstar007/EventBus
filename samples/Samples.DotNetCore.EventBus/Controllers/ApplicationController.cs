using DotNetCore.EventBus.Infrastructure.Dto;
using DotNetCore.EventBus.Infrastructure.Models;
using DotNetCore.EventBus.Infrastructure.ViewModel;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;

namespace Samples.DotNetCore.EventBus.Controllers
{
    /// <summary>
    /// 应用管理控制器
    /// </summary>
    [Route("[controller]")]
    public class ApplicationController : Controller
    {
        private readonly ISqlSugarClient _db;

        public ApplicationController(ISqlSugarClient db)
        {
            _db = db;
        }

        /// <summary>
        /// 应用列表
        /// </summary>
        [HttpGet("Index")]
        public async Task<IActionResult> Index(ApplicationRequest request)
        {
            RefAsync<int> total = new();
            var data = await _db.Queryable<Applications>()
                .WhereIF(!string.IsNullOrEmpty(request.AppName), x => x.AppName.Contains(request.AppName))
                .WhereIF(!string.IsNullOrEmpty(request.ClientId), x => x.ClientId.Contains(request.ClientId))
                .WhereIF(request.Status.HasValue, x => x.Status == request.Status)
                .Select(x => new ApplicationResponse()
                {
                    Id = x.Id,
                    AppName = x.AppName,
                    AppDescription = x.AppDescription,
                    ClientId = x.ClientId,
                    ClientSecret = x.ClientSecret,
                    Status = x.Status,
                    CreatedName = x.CreatedName,
                    CreatedTime = x.CreatedTime,
                    ModifiedTime = x.ModifiedTime,
                })
                .OrderByDescending(x => x.Id)
                .ToPageListAsync(request.PageIndex, request.PageSize, total);
            var page = new PaginationViewModel<ApplicationResponse>(request.PageIndex, request.PageSize, data, total);
            return View(new ApplicationViewModel() { Page = page });
        }

        /// <summary>
        /// 新增应用
        /// </summary>
        [HttpGet("Create")]
        public IActionResult Create()
        {
            return View();
        }

        /// <summary>
        /// 新增应用
        /// </summary>
        [HttpPost("Create")]
        public async Task<IActionResult> Create([FromForm] ApplicationCreateRequest request)
        {
            if (string.IsNullOrEmpty(request.AppName))
            {
                ViewData["Error"] = "应用名称不能为空";
                return View(request);
            }
            if (string.IsNullOrEmpty(request.ClientId))
            {
                ViewData["Error"] = "客户端id不能为空";
                return View(request);
            }
            if (string.IsNullOrEmpty(request.ClientSecret))
            {
                ViewData["Error"] = "客户端密钥不能为空";
                return View(request);
            }
            var isExists = await _db.Queryable<Applications>()
                .Where(x => x.ClientId == request.ClientId)
                .AnyAsync();
            if (isExists)
            {
                ViewData["Error"] = "客户端id已存在";
                return View(request);
            }

            var model = new Applications()
            {
                AppName = request.AppName.Trim(),
                AppDescription = request.AppDescription,
                ClientId = request.ClientId.Trim(),
                ClientSecret = request.ClientSecret.Trim(),
                Status = request.Status,
                Remark = request.Remark,
                CreatedBy = "1",
                CreatedName = "1",
                CreatedTime = DateTime.Now,
            };
            var result = await _db.Insertable(model).ExecuteCommandAsync();
            if (result <= 0)
            {
                ViewData["Error"] = "创建失败";
                return View(request);
            }
            return Redirect("Index");
        }

        /// <summary>
        /// 编辑应用
        /// </summary>
        [HttpGet("Edit")]
        public async Task<IActionResult> Edit(long id)
        {
            var model = await _db.Queryable<Applications>()
                .Where(x => x.Id == id)
                .FirstAsync();
            if (model == null)
            {
                return Redirect("Index");
            }
            return View(new ApplicationEditRequest()
            {
                Id = model.Id,
                AppName = model.AppName,
                AppDescription = model.AppDescription,
                ClientId = model.ClientId,
                ClientSecret = model.ClientSecret,
                Status = model.Status,
                Remark = model.Remark,
            });
        }

        /// <summary>
        /// 编辑应用
        /// </summary>
        [HttpPost("Edit")]
        public async Task<IActionResult> Edit([FromForm] ApplicationEditRequest request)
        {
            var model = await _db.Queryable<Applications>()
                .Where(x => x.Id == request.Id)
                .FirstAsync();
            if (model == null)
            {
                return Redirect("Index");
            }
            if (string.IsNullOrEmpty(request.AppName))
            {
                ViewData["Error"] = "应用名称不能为空";
                return View(request);
            }
            if (string.IsNullOrEmpty(request.ClientId))
            {
                ViewData["Error"] = "客户端id不能为空";
                return View(request);
            }
            if (string.IsNullOrEmpty(request.ClientSecret))
            {
                ViewData["Error"] = "客户端密钥不能为空";
                return View(request);
            }
            var isExists = await _db.Queryable<Applications>()
                .Where(x => x.ClientId == request.ClientId && x.Id != request.Id)
                .AnyAsync();
            if (isExists)
            {
                ViewData["Error"] = "客户端id已存在";
                return View(request);
            }

            model.AppName = request.AppName.Trim();
            model.AppDescription = request.AppDescription;
            model.ClientId = request.ClientId.Trim();
            model.ClientSecret = request.ClientSecret.Trim();
            model.Status = request.Status;
            model.Remark = request.Remark;
            model.ModifiedBy = "1";
            model.ModifiedName = "1";
            model.ModifiedTime = DateTime.Now;
            var result = await _db.Updateable(model).ExecuteCommandAsync();
            if (result <= 0)
            {
                ViewData["Error"] = "保存失败";
                return View(request);
            }
            return Redirect("Index");
        }

        /// <summary>
        /// 查看应用
        /// </summary>
        [HttpGet("Detail")]
        public async Task<IActionResult> Detail(long id)
        {
            var model = await _db.Queryable<Applications>()
                .Where(x => x.Id == id)
                .FirstAsync();
            if (model == null)
            {
                return Redirect("Index");
            }
            return View(model);
        }

        /// <summary>
        /// 删除应用
        /// </summary>
        [HttpPost("Delete")]
        public async Task<IActionResult> Delete(long id)
        {
            var result = await _db.Deleteable<Applications>()
                .Where(x => x.Id == id)
                .ExecuteCommandAsync();
            if (result <= 0)
            {
                return Redirect("Index");
            }
            return Redirect("Index");
        }
    }
}
