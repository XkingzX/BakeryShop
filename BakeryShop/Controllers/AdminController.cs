using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using BakeryShop.ViewModels;
using BakeryShop.Models;
using System.Linq;
using System.Threading.Tasks;
using System;
using System.Collections.Generic;

namespace BakeryShop.Controllers
{
    [Authorize(Roles = "Owner")]
    public class AdminController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole<int>> _roleManager;

        public AdminController(UserManager<ApplicationUser> userManager, RoleManager<IdentityRole<int>> roleManager)
        {
            _userManager = userManager;
            _roleManager = roleManager;
        }

        public IActionResult Owner()
        {
            return View();
        }

        [Authorize(Roles = "Seller")]
        public IActionResult Seller()
        {
            return View();
        }

        [Authorize(Roles = "Owner,Seller")]
        public IActionResult Chat()
        {
            return View();
        }

        public IActionResult AdminOrders()
        {
            return View();
        }

        public async Task<IActionResult> Staff()
        {
            var users = await _userManager.GetUsersInRoleAsync("Seller");
            var staffList = users.Select(u => new StaffViewModel
            {
                Id = u.Id.ToString(),
                FullName = string.IsNullOrWhiteSpace(u.FullName) ? "Vui lòng điền!" : u.FullName,
                Email = u.Email,
                IsEmailConfirmed = u.EmailConfirmed,
                PhoneNumber = string.IsNullOrWhiteSpace(u.PhoneNumber) ? "Vui lòng điền!" : u.PhoneNumber,
                Address = string.IsNullOrWhiteSpace(u.Address) ? "Vui lòng điền!" : u.Address,
                CreatedDate = u.CreatedAt,
                Role = u.Role
            }).ToList();

            return View(staffList);
        }

        [HttpGet]
        public IActionResult AddStaff()
        {
            var model = new StaffViewModel
            {
                CreatedDate = DateTime.Now
            };
            model.LogMessages.Add("GET AddStaff called.");
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddStaff(StaffViewModel model, string password)
        {
            model.LogMessages.Clear();
            model.LogMessages.Add($"POST AddStaff called with FullName: {model.FullName}, Email: {model.Email}, Password: {password}, Id: {model.Id}");

            // Xóa validation lỗi của Id nếu có
            if (ModelState.ContainsKey("Id"))
            {
                ModelState["Id"].Errors.Clear();
                ModelState["Id"].ValidationState = Microsoft.AspNetCore.Mvc.ModelBinding.ModelValidationState.Valid;
            }

            if (ModelState.IsValid)
            {
                model.LogMessages.Add("ModelState is valid. Creating new ApplicationUser.");
                var user = new ApplicationUser
                {
                    UserName = model.Email,
                    Email = model.Email,
                    FullName = string.IsNullOrWhiteSpace(model.FullName) ? "Vui lòng điền!" : model.FullName,
                    PhoneNumber = string.IsNullOrWhiteSpace(model.PhoneNumber) ? null : model.PhoneNumber,
                    Address = string.IsNullOrWhiteSpace(model.Address) ? null : model.Address,
                    Role = model.Role ?? "Seller",
                    CreatedAt = model.CreatedDate,
                    EmailConfirmed = true
                };

                model.LogMessages.Add($"Attempting to create user with Email: {user.Email}");
                var result = await _userManager.CreateAsync(user, password);
                if (result.Succeeded)
                {
                    model.LogMessages.Add("User created successfully. Adding role 'Seller'.");
                    await _userManager.AddToRoleAsync(user, "Seller");
                    TempData["SuccessMessage"] = "Thêm nhân viên thành công!";
                    model.LogMessages.Add("Redirecting to Staff action.");
                    return RedirectToAction("Staff");
                }

                model.LogMessages.Add("User creation failed.");
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                    model.LogMessages.Add($"Error: {error.Description}");
                }
            }
            else
            {
                model.LogMessages.Add("ModelState is invalid.");
                foreach (var error in ModelState.Values.SelectMany(v => v.Errors))
                {
                    model.LogMessages.Add($"Validation Error: {error.ErrorMessage}");
                }
            }

            model.LogMessages.Add("Returning View with current model.");
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> EditStaff(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                return NotFound();
            }

            var model = new StaffViewModel
            {
                Id = user.Id.ToString(),
                FullName = user.FullName,
                Email = user.Email,
                IsEmailConfirmed = user.EmailConfirmed,
                PhoneNumber = user.PhoneNumber,
                Address = user.Address,
                CreatedDate = user.CreatedAt,
                Role = user.Role
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditStaff(StaffViewModel model)
        {
            if (ModelState.IsValid)
            {
                var user = await _userManager.FindByIdAsync(model.Id);
                if (user == null)
                {
                    return NotFound();
                }

                user.FullName = string.IsNullOrWhiteSpace(model.FullName) ? "Vui lòng điền!" : model.FullName;
                user.PhoneNumber = string.IsNullOrWhiteSpace(model.PhoneNumber) ? "Vui lòng điền!" : model.PhoneNumber;
                user.Address = string.IsNullOrWhiteSpace(model.Address) ? "Vui lòng điền!" : model.Address;
                user.CreatedAt = model.CreatedDate;

                if (user.Email != model.Email)
                {
                    var existingUser = await _userManager.FindByEmailAsync(model.Email);
                    if (existingUser != null && existingUser.Id != int.Parse(model.Id))
                    {
                        ModelState.AddModelError("Email", "Email đã tồn tại trong hệ thống");
                        return View(model);
                    }

                    user.Email = model.Email;
                    user.UserName = model.Email;
                    user.NormalizedEmail = model.Email.ToUpper();
                    user.NormalizedUserName = model.Email.ToUpper();
                }

                var result = await _userManager.UpdateAsync(user);

                if (result.Succeeded)
                {
                    TempData["SuccessMessage"] = "Cập nhật thông tin thành công!";
                    return RedirectToAction("Staff");
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }
            }

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> UpdateRole(string userId, string role)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return NotFound();
            }

            if (user.Role == "Owner")
            {
                TempData["ErrorMessage"] = "Không thể thay đổi quyền của Owner!";
                return RedirectToAction("Staff");
            }

            var currentRoles = await _userManager.GetRolesAsync(user);
            await _userManager.RemoveFromRolesAsync(user, currentRoles);
            await _userManager.AddToRoleAsync(user, role);

            user.Role = role;
            await _userManager.UpdateAsync(user);

            TempData["SuccessMessage"] = "Cập nhật quyền thành công!";
            return RedirectToAction("Staff");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteStaff(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return NotFound();
            }

            if (user.Role == "Owner")
            {
                TempData["ErrorMessage"] = "Không thể xóa tài khoản Owner!";
                return RedirectToAction("Staff");
            }

            var result = await _userManager.DeleteAsync(user);
            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Xóa nhân viên thành công!";
            }
            else
            {
                TempData["ErrorMessage"] = "Xóa nhân viên thất bại!";
            }

            return RedirectToAction("Staff");
        }

        public async Task<IActionResult> StaffDetails(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                return NotFound();
            }

            var model = new StaffViewModel
            {
                Id = user.Id.ToString(),
                FullName = user.FullName,
                Email = user.Email,
                IsEmailConfirmed = user.EmailConfirmed,
                PhoneNumber = user.PhoneNumber,
                Address = user.Address,
                CreatedDate = user.CreatedAt,
                Role = user.Role
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(string userId, string newPassword)
        {
            if (string.IsNullOrEmpty(newPassword) || newPassword.Length < 6)
            {
                TempData["ErrorMessage"] = "Mật khẩu phải có ít nhất 6 ký tự!";
                return RedirectToAction("StaffDetails", new { id = userId });
            }

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return NotFound();
            }

            var removePasswordResult = await _userManager.RemovePasswordAsync(user);
            if (!removePasswordResult.Succeeded)
            {
                TempData["ErrorMessage"] = "Không thể đặt lại mật khẩu!";
                return RedirectToAction("StaffDetails", new { id = userId });
            }

            var addPasswordResult = await _userManager.AddPasswordAsync(user, newPassword);
            if (addPasswordResult.Succeeded)
            {
                TempData["SuccessMessage"] = "Đã đặt lại mật khẩu thành công!";
            }
            else
            {
                TempData["ErrorMessage"] = "Không thể đặt lại mật khẩu!";
            }

            return RedirectToAction("StaffDetails", new { id = userId });
        }
    }
}