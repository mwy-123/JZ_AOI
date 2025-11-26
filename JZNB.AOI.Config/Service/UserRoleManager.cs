using JZNB.AOI.Alarm.Service;
using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.DbModel.Base;
using PHAI.SEMI.AOI.DAL;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Config.Service
{
    public class UserRoleManager
    {
        #region 单例模式

        private static readonly Lazy<UserRoleManager> _instance = new(() => new UserRoleManager(), LazyThreadSafetyMode.ExecutionAndPublication);
        public static UserRoleManager Instance => _instance.Value;


        private UserRoleManager()
        {
            _userDb = BaseDBService<UserInfo>.Instance;
            _roleDb = BaseDBService<RoleInfo>.Instance;
        }

        #endregion

        #region 私有字段

        private readonly BaseDBService<UserInfo>? _userDb;
        private readonly BaseDBService<RoleInfo>? _roleDb;
        private readonly object _lockObj = new();
        private const string ModuleName = "UserRoleManager";

        #endregion

        #region 属性

        /// <summary>
        /// 是否已登录
        /// </summary>
        public bool IsLoggedIn => GlobalData.CurrentUser != null;

        /// <summary>
        /// 登录状态变化事件
        /// </summary>
        public event EventHandler<UserInfo?>? LoginStatusChanged;

        #endregion

        #region 用户管理实现

        /// <summary>
        /// 删除用户
        /// </summary>
        public bool DeleteUser(UserInfo userInfo)
        {
            try
            {
                if (_userDb == null) return false;

                _userDb?.Delete(userInfo);
                var isUserName = _roleDb?.Context.Queryable<RoleInfo>().Where(r => r.RoleId == userInfo.
                RoleId).First();
                if (isUserName != null)
                { 
                    _roleDb?.Delete(isUserName);
                }
               return true;
            }
            catch (Exception ex)
            {
                LogService.Instance?.Error($"DeleteUser Error: {ex.Message}", ModuleName);
                return false;
            }
        }

        /// <summary>
        /// 根据ID获取用户
        /// </summary>
        public UserInfo? GetUser(int userId)
        {
            try
            {
                if (_userDb == null) return null;

                return _userDb.Context.Queryable<UserInfo>()
                    .Includes(u => u.RoleInfo)
                    .Where(u => u.UserId == userId && !u.IsDeleted)
                    .First();
            }
            catch (Exception ex)
            {
                LogService.Instance?.Error($"GetUserById Error: {ex.Message}", ModuleName);
                return null;
            }
        }

        /// <summary>
        /// 根据用户名获取用户
        /// </summary>
        public UserInfo? GetUser(string userName)
        {
            try
            {
                if (_userDb == null) return null;

                return _userDb.Context.Queryable<UserInfo>()
                    .Includes(u => u.RoleInfo)
                    .Where(u => u.UserName == userName)
                    .First();
            }
            catch (Exception ex)
            {
                LogService.Instance?.Error($"GetUserByName Error: {ex.Message}", ModuleName);
                return null;
            }
        }

        /// <summary>
        /// 获取所有用户
        /// </summary>
        public List<UserInfo> GetAllUsers()
        {
            try
            {
                if (_userDb == null) return new List<UserInfo>();

                return _userDb.Context.Queryable<UserInfo>()
                    .Includes(u => u.RoleInfo)
                    .ToList();
            }
            catch (Exception ex)
            {
                LogService.Instance?.Error($"GetAllUsers Error: {ex.Message}", ModuleName);
                return new List<UserInfo>();
            }
        }

        /// <summary>
        /// 根据角色ID获取用户列表
        /// </summary>
        public List<UserInfo> GetUsersByRoleId(int roleId)
        {
            try
            {
                if (_userDb == null) return new List<UserInfo>();

                return _userDb.Context.Queryable<UserInfo>()
                    .Includes(u => u.RoleInfo)
                    .Where(u => u.RoleId == roleId)
                    .ToList();
            }
            catch (Exception ex)
            {
                LogService.Instance?.Error($"GetUsersByRoleId Error: {ex.Message}", ModuleName);
                return new List<UserInfo>();
            }
        }

        /// <summary>
        /// 根据用户等级获取用户列表
        /// </summary>
        public List<UserInfo> GetUsersByLevel(UserLevel userLevel)
        {
            try
            {
                if (_userDb == null) return new List<UserInfo>();

                return _userDb.Context.Queryable<UserInfo>()
                    .Includes(u => u.RoleInfo)
                    .Where(u => u.UserLevel == userLevel)
                    .ToList();
            }
            catch (Exception ex)
            {
                LogService.Instance?.Error($"GetUsersByLevel Error: {ex.Message}", ModuleName);
                return new List<UserInfo>();
            }
        }

        /// <summary>
        /// 检查用户名是否存在
        /// </summary>
        public bool IsUserNameExists(string userName)
        {
            try
            {
                if (_userDb == null) return true;

                return _userDb.Context.Queryable<UserInfo>()
                    .Where(u => u.UserName == userName && !u.IsDeleted)
                    .Any();
            }
            catch (Exception ex)
            {
                LogService.Instance?.Error($"IsUserNameExists Error: {ex.Message}", ModuleName);
                return true;
            }
        }

        /// <summary>
        /// 恢复已删除的用户
        /// </summary>
        public bool RestoreUser(int userId)
        {
            try
            {
                if (_userDb == null) return false;

                var result = _userDb.Context.Updateable<UserInfo>()
                    .SetColumns(u => u.IsDeleted == false)
                    .Where(u => u.UserId == userId)
                    .ExecuteCommand();

                return result > 0;
            }
            catch (Exception ex)
            {
                LogService.Instance?.Error($"RestoreUser Error: {ex.Message}", ModuleName);
                return false;
            }
        }

        #endregion

        #region 用户认证实现

        /// <summary>
        /// 用户登录验证
        /// </summary>
        public UserInfo? Login(string userName, string password)
        {
            try
            {
                lock (_lockObj)
                {
                    if (_userDb == null) return null;

                    var user = _userDb.Context.Queryable<UserInfo>()
                        .Includes(u => u.RoleInfo)
                        .Where(u => u.UserName == userName &&
                                   u.Password == password) .First();

                    if (user != null)
                    {
                        // 设置全局当前用户
                        GlobalData.CurrentUser = user;
                        LoginStatusChanged?.Invoke(this, GlobalData.CurrentUser);
                        LogService.Instance?.Info($"User '{userName}' logged in successfully.", ModuleName);
                    }
                    else
                    {
                        LogService.Instance?.Warn($"Login failed for user '{userName}'.", ModuleName);
                    }

                    return user;
                }
            }
            catch (Exception ex)
            {
                LogService.Instance?.Error($"Login Error: {ex.Message}", ModuleName);
                return null;
            }
        }

        /// <summary>
        /// 登出
        /// </summary>
        public void Logout()
        {
            lock (_lockObj)
            {
                var userName = GlobalData.CurrentUser?.UserName ?? "Unknown";
                GlobalData.CurrentUser = null;
                LoginStatusChanged?.Invoke(this, null);
                LogService.Instance?.Info($"User '{userName}' logged out.", ModuleName);
            }
        }

        /// <summary>
        /// 修改密码
        /// </summary>
        public bool ChangePassword(int userId, string oldPassword, string newPassword)
        {
            try
            {
                if (_userDb == null) return false;

                // 验证旧密码
                if (!ValidatePassword(userId, oldPassword))
                {
                    return false;
                }
                var result = _userDb.Context.Updateable<UserInfo>()
                    .SetColumns(u => u.Password == oldPassword)
                    .Where(u => u.UserId == userId)
                    .ExecuteCommand();

                return result > 0;
            }
            catch (Exception ex)
            {
                LogService.Instance?.Error($"ChangePassword Error: {ex.Message}", ModuleName);
                return false;
            }
        }

        /// <summary>
        /// 重置密码（管理员操作）
        /// </summary>
        public bool ResetPassword(int userId, string newPassword)
        {
            try
            {
                if (_userDb == null) return false;

                var result = _userDb.Context.Updateable<UserInfo>()
                    .SetColumns(u => u.Password == newPassword)
                    .Where(u => u.UserId == userId)
                    .ExecuteCommand();

                return result > 0;
            }
            catch (Exception ex)
            {
                LogService.Instance?.Error($"ResetPassword Error: {ex.Message}", ModuleName);
                return false;
            }
        }

        /// <summary>
        /// 验证密码
        /// </summary>
        public bool ValidatePassword(int userId, string password)
        {
            try
            {
                if (_userDb == null) return false;
                return _userDb.Context.Queryable<UserInfo>()
                    .Where(u => u.UserId == userId && u.Password == password)
                    .Any();
            }
            catch (Exception ex)
            {
                LogService.Instance?.Error($"ValidatePassword Error: {ex.Message}", ModuleName);
                return false;
            }
        }

        #endregion

        #region 用户角色管理实现

        /// <summary>
        /// 为用户分配角色
        /// </summary>
        public bool AssignRole(int userId, int roleId)
        {
            try
            {
                if (_userDb == null) return false;

                // 检查角色是否存在
                var role = GetRoleById(roleId);
                if (role == null) return false;

                var result = _userDb.Context.Updateable<UserInfo>()
                    .SetColumns(u => u.RoleId == roleId)
                    .Where(u => u.UserId == userId)
                    .ExecuteCommand();

                // 如果修改的是当前登录用户，更新GlobalData
                if (result > 0 && GlobalData.CurrentUser?.UserId == userId)
                {
                    GlobalData.CurrentUser.RoleId = roleId;
                    GlobalData.CurrentUser.RoleInfo = role;
                }

                return result > 0;
            }
            catch (Exception ex)
            {
                LogService.Instance?.Error($"AssignRole Error: {ex.Message}", ModuleName);
                return false;
            }
        }

        /// <summary>
        /// 修改用户等级
        /// </summary>
        public bool ChangeUserLevel(int userId, UserLevel userLevel)
        {
            try
            {
                if (_userDb == null) return false;

                var result = _userDb.Context.Updateable<UserInfo>()
                    .SetColumns(u => u.UserLevel == userLevel)
                    .Where(u => u.UserId == userId)
                    .ExecuteCommand();

                // 如果修改的是当前登录用户，更新GlobalData
                if (result > 0 && GlobalData.CurrentUser?.UserId == userId)
                {
                    GlobalData.CurrentUser.UserLevel = userLevel;
                }

                return result > 0;
            }
            catch (Exception ex)
            {
                LogService.Instance?.Error($"ChangeUserLevel Error: {ex.Message}", ModuleName);
                return false;
            }
        }

        /// <summary>
        /// 获取用户的角色信息
        /// </summary>
        public RoleInfo? GetUserRole(int userId)
        {
            try
            {
                var user = GetUser(userId);
                return user?.RoleInfo;
            }
            catch (Exception ex)
            {
                LogService.Instance?.Error($"GetUserRole Error: {ex.Message}", ModuleName);
                return null;
            }
        }

        #endregion

        #region 角色管理实现

        /// <summary>
        /// 添加角色
        /// </summary>
        public bool AddRole(RoleInfo roleInfo)
        {
            try
            {
                if (_roleDb == null) return false;
                if (string.IsNullOrWhiteSpace(roleInfo.RoleName)) return false;
                if (IsRoleNameExists(roleInfo.RoleName)) return false;

                roleInfo.IsDeleted = false;

                var result = _roleDb.Context.Insertable(roleInfo).ExecuteCommand();
                return result > 0;
            }
            catch (Exception ex)
            {
                LogService.Instance?.Error($"AddRole Error: {ex.Message}", ModuleName);
                return false;
            }
        }

        /// <summary>
        /// 删除角色（软删除）
        /// </summary>
        public bool DeleteRole(int roleId)
        {
            try
            {
                if (_roleDb == null) return false;

                // 检查角色是否被使用
                if (IsRoleInUse(roleId)) return false;

                var result = _roleDb.Context.Updateable<RoleInfo>()
                    .SetColumns(r => r.IsDeleted == true)
                    .Where(r => r.RoleId == roleId)
                    .ExecuteCommand();

                return result > 0;
            }
            catch (Exception ex)
            {
                LogService.Instance?.Error($"DeleteRole Error: {ex.Message}", ModuleName);
                return false;
            }
        }

        /// <summary>
        /// 硬删除角色
        /// </summary>
        public bool HardDeleteRole(int roleId)
        {
            try
            {
                if (_roleDb == null) return false;

                // 检查角色是否被使用
                if (IsRoleInUse(roleId)) return false;

                var result = _roleDb.Context.Deleteable<RoleInfo>()
                    .Where(r => r.RoleId == roleId)
                    .ExecuteCommand();

                return result > 0;
            }
            catch (Exception ex)
            {
                LogService.Instance?.Error($"HardDeleteRole Error: {ex.Message}", ModuleName);
                return false;
            }
        }

        /// <summary>
        /// 更新角色信息
        /// </summary>
        public bool UpdateRole(RoleInfo roleInfo)
        {
            try
            {
                if (_roleDb == null) return false;

                var result = _roleDb.Context.Updateable(roleInfo)
                    .ExecuteCommand();

                // 如果修改的是当前登录用户的角色，更新GlobalData
                if (result > 0 && GlobalData.CurrentUser?.RoleId == roleInfo.RoleId)
                {
                    GlobalData.CurrentUser.RoleInfo = roleInfo;
                }

                return result > 0;
            }
            catch (Exception ex)
            {
                LogService.Instance?.Error($"UpdateRole Error: {ex.Message}", ModuleName);
                return false;
            }
        }

        /// <summary>
        /// 根据ID获取角色
        /// </summary>
        public RoleInfo? GetRoleById(int roleId)
        {
            try
            {
                if (_roleDb == null) return null;

                return _roleDb.Context.Queryable<RoleInfo>()
                    .Where(r => r.RoleId == roleId && !r.IsDeleted)
                    .First();
            }
            catch (Exception ex)
            {
                LogService.Instance?.Error($"GetRoleById Error: {ex.Message}", ModuleName);
                return null;
            }
        }

        /// <summary>
        /// 根据角色名获取角色
        /// </summary>
        public RoleInfo? GetRoleByName(string roleName)
        {
            try
            {
                if (_roleDb == null) return null;

                return _roleDb.Context.Queryable<RoleInfo>()
                    .Where(r => r.RoleName == roleName && !r.IsDeleted)
                    .First();
            }
            catch (Exception ex)
            {
                LogService.Instance?.Error($"GetRoleByName Error: {ex.Message}", ModuleName);
                return null;
            }
        }

        /// <summary>
        /// 获取所有角色（不包含软删除）
        /// </summary>
        public List<RoleInfo> GetAllRoles()
        {
            try
            {
                if (_roleDb == null) return new List<RoleInfo>();

                return _roleDb.Context.Queryable<RoleInfo>()
                    .Where(r => !r.IsDeleted)
                    .ToList();
            }
            catch (Exception ex)
            {
                LogService.Instance?.Error($"GetAllRoles Error: {ex.Message}", ModuleName);
                return new List<RoleInfo>();
            }
        }

        /// <summary>
        /// 获取所有角色（包含软删除）
        /// </summary>
        public List<RoleInfo> GetAllRolesIncludeDeleted()
        {
            try
            {
                if (_roleDb == null) return new List<RoleInfo>();

                return _roleDb.Context.Queryable<RoleInfo>()
                    .ToList();
            }
            catch (Exception ex)
            {
                LogService.Instance?.Error($"GetAllRolesIncludeDeleted Error: {ex.Message}", ModuleName);
                return new List<RoleInfo>();
            }
        }

        /// <summary>
        /// 检查角色名是否存在
        /// </summary>
        public bool IsRoleNameExists(string roleName)
        {
            try
            {
                if (_roleDb == null) return true;

                return _roleDb.Context.Queryable<RoleInfo>()
                    .Where(r => r.RoleName == roleName && !r.IsDeleted)
                    .Any();
            }
            catch (Exception ex)
            {
                LogService.Instance?.Error($"IsRoleNameExists Error: {ex.Message}", ModuleName);
                return true;
            }
        }

        /// <summary>
        /// 恢复已删除的角色
        /// </summary>
        public bool RestoreRole(int roleId)
        {
            try
            {
                if (_roleDb == null) return false;

                var result = _roleDb.Context.Updateable<RoleInfo>()
                    .SetColumns(r => r.IsDeleted == false)
                    .Where(r => r.RoleId == roleId)
                    .ExecuteCommand();

                return result > 0;
            }
            catch (Exception ex)
            {
                LogService.Instance?.Error($"RestoreRole Error: {ex.Message}", ModuleName);
                return false;
            }
        }

        /// <summary>
        /// 检查角色是否被使用
        /// </summary>
        public bool IsRoleInUse(int roleId)
        {
            try
            {
                if (_userDb == null) return true;

                return _userDb.Context.Queryable<UserInfo>()
                    .Where(u => u.RoleId == roleId && !u.IsDeleted)
                    .Any();
            }
            catch (Exception ex)
            {
                LogService.Instance?.Error($"IsRoleInUse Error: {ex.Message}", ModuleName);
                return true;
            }
        }

        #endregion

        #region 权限设置实现

        /// <summary>
        /// 设置角色的Recipe权限
        /// </summary>
        public bool SetRecipePermission(int roleId, bool enable)
        {
            try
            {
                if (_roleDb == null) return false;

                var result = _roleDb.Context.Updateable<RoleInfo>()
                    .SetColumns(r => r.EnableRecipe == enable)
                    .Where(r => r.RoleId == roleId)
                    .ExecuteCommand();

                // 更新当前用户的角色信息
                UpdateCurrentUserRoleIfNeeded(roleId);

                return result > 0;
            }
            catch (Exception ex)
            {
                LogService.Instance?.Error($"SetRecipePermission Error: {ex.Message}", ModuleName);
                return false;
            }
        }

        /// <summary>
        /// 设置角色的历史记录权限
        /// </summary>
        public bool SetHistoryPermission(int roleId, bool enable)
        {
            try
            {
                if (_roleDb == null) return false;

                var result = _roleDb.Context.Updateable<RoleInfo>()
                    .SetColumns(r => r.EnableHistory == enable)
                    .Where(r => r.RoleId == roleId)
                    .ExecuteCommand();

                UpdateCurrentUserRoleIfNeeded(roleId);

                return result > 0;
            }
            catch (Exception ex)
            {
                LogService.Instance?.Error($"SetHistoryPermission Error: {ex.Message}", ModuleName);
                return false;
            }
        }

        /// <summary>
        /// 设置角色的手动操作权限
        /// </summary>
        public bool SetManualPermission(int roleId, bool enable)
        {
            try
            {
                if (_roleDb == null) return false;

                var result = _roleDb.Context.Updateable<RoleInfo>()
                    .SetColumns(r => r.EnableManual == enable)
                    .Where(r => r.RoleId == roleId)
                    .ExecuteCommand();

                UpdateCurrentUserRoleIfNeeded(roleId);

                return result > 0;
            }
            catch (Exception ex)
            {
                LogService.Instance?.Error($"SetManualPermission Error: {ex.Message}", ModuleName);
                return false;
            }
        }

        /// <summary>
        /// 设置角色的配置权限
        /// </summary>
        public bool SetConfigPermission(int roleId, bool enable)
        {
            try
            {
                if (_roleDb == null) return false;

                var result = _roleDb.Context.Updateable<RoleInfo>()
                    .SetColumns(r => r.EnableConfig == enable)
                    .Where(r => r.RoleId == roleId)
                    .ExecuteCommand();

                UpdateCurrentUserRoleIfNeeded(roleId);

                return result > 0;
            }
            catch (Exception ex)
            {
                LogService.Instance?.Error($"SetConfigPermission Error: {ex.Message}", ModuleName);
                return false;
            }
        }

        /// <summary>
        /// 批量设置角色权限
        /// </summary>
        public bool SetPermissions(int roleId, bool enableRecipe, bool enableHistory, bool enableManual, bool enableConfig)
        {
            try
            {
                if (_roleDb == null) return false;

                var role = GetRoleById(roleId);
                if (role == null) return false;

                role.EnableRecipe = enableRecipe;
                role.EnableHistory = enableHistory;
                role.EnableManual = enableManual;
                role.EnableConfig = enableConfig;

                var result = UpdateRole(role);

                return result;
            }
            catch (Exception ex)
            {
                LogService.Instance?.Error($"SetPermissions Error: {ex.Message}", ModuleName);
                return false;
            }
        }

        #endregion

        #region 权限检查实现（基于用户ID）

        /// <summary>
        /// 检查用户是否有Recipe权限
        /// </summary>
        public bool HasRecipePermission(int userId)
        {
            var role = GetUserRole(userId);
            return role?.EnableRecipe ?? false;
        }

        /// <summary>
        /// 检查用户是否有历史记录权限
        /// </summary>
        public bool HasHistoryPermission(int userId)
        {
            var role = GetUserRole(userId);
            return role?.EnableHistory ?? false;
        }

        /// <summary>
        /// 检查用户是否有手动操作权限
        /// </summary>
        public bool HasManualPermission(int userId)
        {
            var role = GetUserRole(userId);
            return role?.EnableManual ?? false;
        }

        /// <summary>
        /// 检查用户是否有配置权限
        /// </summary>
        public bool HasConfigPermission(int userId)
        {
            var role = GetUserRole(userId);
            return role?.EnableConfig ?? false;
        }

        /// <summary>
        /// 获取用户的所有权限
        /// </summary>
        public PermissionInfo? GetUserPermissions(int userId)
        {
            try
            {
                var role = GetUserRole(userId);
                if (role == null) return null;

                return new PermissionInfo
                {
                    EnableRecipe = role.EnableRecipe,
                    EnableHistory = role.EnableHistory,
                    EnableManual = role.EnableManual,
                    EnableConfig = role.EnableConfig
                };
            }
            catch (Exception ex)
            {
                LogService.Instance?.Error($"GetUserPermissions Error: {ex.Message}", ModuleName);
                return null;
            }
        }

        #endregion

        #region 当前用户权限检查（快捷方法）

        /// <summary>
        /// 检查当前用户是否有指定权限
        /// </summary>
        public bool HasPermission(PermissionType permissionType)
        {
            if (GlobalData.CurrentUser == null) return false;

            return permissionType switch
            {
                PermissionType.Recipe => HasRecipePermission(GlobalData.CurrentUser.UserId),
                PermissionType.History => HasHistoryPermission(GlobalData.CurrentUser.UserId),
                PermissionType.Manual => HasManualPermission(GlobalData.CurrentUser.UserId),
                PermissionType.Config => HasConfigPermission(GlobalData.CurrentUser.UserId),
                _ => false
            };
        }

        /// <summary>
        /// 快速检查当前登录用户是否有Recipe权限
        /// </summary>
        public bool CanAccessRecipe()
        {
            return GlobalData.CurrentUser != null &&
                   (GlobalData.CurrentUser.RoleInfo?.EnableRecipe ??
                    HasRecipePermission(GlobalData.CurrentUser.UserId));
        }

        /// <summary>
        /// 快速检查当前登录用户是否有History权限
        /// </summary>
        public bool CanAccessHistory()
        {
            return GlobalData.CurrentUser != null &&
                   (GlobalData.CurrentUser.RoleInfo?.EnableHistory ??
                    HasHistoryPermission(GlobalData.CurrentUser.UserId));
        }

        /// <summary>
        /// 快速检查当前登录用户是否有Manual权限
        /// </summary>
        public bool CanAccessManual()
        {
            return GlobalData.CurrentUser != null &&
                   (GlobalData.CurrentUser.RoleInfo?.EnableManual ??
                    HasManualPermission(GlobalData.CurrentUser.UserId));
        }

        /// <summary>
        /// 快速检查当前登录用户是否有Config权限
        /// </summary>
        public bool CanAccessConfig()
        {
            return GlobalData.CurrentUser != null &&
                   (GlobalData.CurrentUser.RoleInfo?.EnableConfig ??
                    HasConfigPermission(GlobalData.CurrentUser.UserId));
        }

        /// <summary>
        /// 获取当前用户的所有权限
        /// </summary>
        public PermissionInfo? GetCurrentUserPermissions()
        {
            if (GlobalData.CurrentUser == null) return null;

            // 优先使用缓存的RoleInfo
            if (GlobalData.CurrentUser.RoleInfo != null)
            {
                return new PermissionInfo
                {
                    EnableRecipe = GlobalData.CurrentUser.RoleInfo.EnableRecipe,
                    EnableHistory = GlobalData.CurrentUser.RoleInfo.EnableHistory,
                    EnableManual = GlobalData.CurrentUser.RoleInfo.EnableManual,
                    EnableConfig = GlobalData.CurrentUser.RoleInfo.EnableConfig
                };
            }

            return GetUserPermissions(GlobalData.CurrentUser.UserId);
        }

        #endregion

        #region 初始化

        /// <summary>
        /// 初始化默认数据
        /// </summary>
        public bool InitializeDefaultData()
        {
            try
            {
                // 创建默认角色
                if (!IsRoleNameExists("Administrator"))
                {
                    var adminRole = new RoleInfo
                    {
                        RoleName = "Administrator",
                        EnableRecipe = true,
                        EnableHistory = true,
                        EnableManual = true,
                        EnableConfig = true,
                        IsDeleted = false
                    };
                    AddRole(adminRole);
                }

                if (!IsRoleNameExists("Operator"))
                {
                    var operatorRole = new RoleInfo
                    {
                        RoleName = "Operator",
                        EnableRecipe = true,
                        EnableHistory = true,
                        EnableManual = true,
                        EnableConfig = false,
                        IsDeleted = false
                    };
                    AddRole(operatorRole);
                }

                if (!IsRoleNameExists("Viewer"))
                {
                    var viewerRole = new RoleInfo
                    {
                        RoleName = "Viewer",
                        EnableRecipe = false,
                        EnableHistory = true,
                        EnableManual = false,
                        EnableConfig = false,
                        IsDeleted = false
                    };
                    AddRole(viewerRole);
                }

                // 创建默认管理员账户
                if (!IsUserNameExists("admin"))
                {
                    var adminRole = GetRoleByName("Administrator");
                    if (adminRole != null)
                    {
                        var adminUser = new UserInfo
                        {
                            UserName = "admin",
                            Password = "admin123", // 会在AddUser中加密
                            UserLevel = UserLevel.Admin,
                            RoleId = adminRole.RoleId,
                            IsDeleted = false
                        };
                    }
                }

                LogService.Instance?.Info("Default data initialized successfully.", ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance?.Error($"InitializeDefaultData Error: {ex.Message}", ModuleName);
                return false;
            }
        }

        #endregion

        #region 私有方法
        /// <summary>
        /// 如果需要，更新当前用户的角色信息
        /// </summary>
        private void UpdateCurrentUserRoleIfNeeded(int roleId)
        {
            if (GlobalData.CurrentUser?.RoleId == roleId)
            {
                var role = GetRoleById(roleId);
                if (role != null)
                {
                    GlobalData.CurrentUser.RoleInfo = role;
                }
            }
        }

        #endregion

    }

    /// <summary>
    /// 权限信息类
    /// </summary>
    public class PermissionInfo
    {
        public bool EnableRecipe { get; set; }
        public bool EnableHistory { get; set; }
        public bool EnableManual { get; set; }
        public bool EnableConfig { get; set; }
    }
}
