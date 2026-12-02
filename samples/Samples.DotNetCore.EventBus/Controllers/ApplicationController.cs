using DotNetCore.EventBus.Infrastructure.Dto;
using DotNetCore.EventBus.Infrastructure.Models;
using DotNetCore.EventBus.Infrastructure.ViewModel;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;
using System.Security.Cryptography;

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
                .WhereIF(!string.IsNullOrEmpty(request.ClientId), x => x.ClientId.Contains(request.ClientId))
                .WhereIF(request.Status.HasValue, x => x.Status == request.Status)
                .Select(x => new ApplicationResponse()
                {
                    Id = x.Id,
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
            return View(new ApplicationCreateRequest() { Status = 1 });
        }

        /// <summary>
        /// 新增应用
        /// </summary>
        [HttpPost("Create")]
        public async Task<IActionResult> Create([FromForm] ApplicationCreateRequest request)
        {
            var clientId = request.ClientId?.Trim();
            if (string.IsNullOrEmpty(clientId))
            {
                ViewData["Error"] = "应用ID不能为空";
                return View(request);
            }
            if (clientId.Any(char.IsWhiteSpace))
            {
                ViewData["Error"] = "应用ID不能包含空格";
                return View(request);
            }
            if (await IsClientIdExists(clientId))
            {
                ViewData["Error"] = "应用ID已存在";
                return View(request);
            }

            var model = new Applications()
            {
                AppDescription = request.AppDescription,
                ClientId = clientId,
                ClientSecret = GenerateClientSecret(),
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
            ViewData["HasSecret"] = !string.IsNullOrEmpty(model.ClientSecret);
            return View(new ApplicationEditRequest()
            {
                Id = model.Id,
                AppDescription = model.AppDescription,
                ClientId = model.ClientId,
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
            ViewData["HasSecret"] = !string.IsNullOrEmpty(model.ClientSecret);

            var clientId = request.ClientId?.Trim();
            if (string.IsNullOrEmpty(clientId))
            {
                ViewData["Error"] = "应用ID不能为空";
                return View(request);
            }
            if (clientId.Any(char.IsWhiteSpace))
            {
                ViewData["Error"] = "应用ID不能包含空格";
                return View(request);
            }
            if (await IsClientIdExists(clientId, request.Id))
            {
                ViewData["Error"] = "应用ID已存在";
                return View(request);
            }

            model.AppDescription = request.AppDescription;
            model.ClientId = clientId;
            if (request.RegenerateSecret)
            {
                model.ClientSecret = GenerateClientSecret();
            }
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
            var model = await _db.Queryable<Applications>()
                .Where(x => x.Id == id)
                .FirstAsync();
            if (model == null)
            {
                return Redirect("Index");
            }
            var isUsed = await _db.Queryable<EventbusSubscribeList>()
                .Where(x => x.ClientId == model.ClientId)
                .AnyAsync();
            if (isUsed)
            {
                TempData["Error"] = "该应用已被订阅事件使用，不能删除";
                return Redirect("Index");
            }
            await _db.Deleteable<Applications>()
                .Where(x => x.Id == id)
                .ExecuteCommandAsync();
            return Redirect("Index");
        }

        private async Task<bool> IsClientIdExists(string clientId, long excludeId = 0)
        {
            return await _db.Queryable<Applications>()
                .Where(x => x.ClientId == clientId && x.Id != excludeId)
                .AnyAsync();
        }

        private static string GenerateClientSecret()
        {
            return Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();
        }
    }
}
