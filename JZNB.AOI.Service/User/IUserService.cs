using JZNB.AOI.Common;
using JZNB.AOI.Model.DbModel.Base;
using JZNB.AOI.Model.User;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Service.User
{
    public interface IUserService
    {
        #region 属性与事件

        /// <summary>
        /// 是否已登录
        /// </summary>
        bool IsLoggedIn { get; }

        /// <summary>
        /// 登录状态变化事件
        /// </summary>
        event EventHandler<UserInfo?>? LoginStatusChanged;

        #endregion

        #region 用户管理

        /// <summary>
        /// 删除用户
        /// </summary>
        /// <param name="userInfo">用户信息</param>
        /// <returns>是否成功</returns>
        bool DeleteUser(UserInfo userInfo);

        /// <summary>
        /// 根据ID获取用户
        /// </summary>
        /// <param name="userId">用户ID</param>
        /// <returns>用户信息</returns>
        UserInfo? GetUser(int userId);

        /// <summary>
        /// 根据用户名获取用户
        /// </summary>
        /// <param name="userName">用户名</param>
        /// <returns>用户信息</returns>
        UserInfo? GetUser(string userName);

        /// <summary>
        /// 获取所有用户
        /// </summary>
        /// <returns>用户列表</returns>
        List<UserInfo> GetAllUsers();

        /// <summary>
        /// 根据角色ID获取用户列表
        /// </summary>
        /// <param name="roleId">角色ID</param>
        /// <returns>用户列表</returns>
        List<UserInfo> GetUsersByRoleId(int roleId);

        /// <summary>
        /// 检查用户名是否存在
        /// </summary>
        /// <param name="userName">用户名</param>
        /// <returns>是否存在</returns>
        bool IsUserNameExists(string userName);

        /// <summary>
        /// 恢复已删除的用户
        /// </summary>
        /// <param name="userId">用户ID</param>
        /// <returns>是否成功</returns>
        bool RestoreUser(int userId);

        #endregion

        #region 用户认证

        /// <summary>
        /// 用户登录验证
        /// </summary>
        /// <param name="userName">用户名</param>
        /// <param name="password">密码</param>
        /// <returns>登录成功返回用户信息，失败返回 null</returns>
        UserInfo? Login(string userName, string password);

        /// <summary>
        /// 登出
        /// </summary>
        void Logout();

        /// <summary>
        /// 修改密码
        /// </summary>
        /// <param name="userId">用户ID</param>
        /// <param name="oldPassword">旧密码</param>
        /// <param name="newPassword">新密码</param>
        /// <returns>是否成功</returns>
        bool ChangePassword(int userId, string oldPassword, string newPassword);

        /// <summary>
        /// 重置密码（管理员操作）
        /// </summary>
        /// <param name="userId">用户ID</param>
        /// <param name="newPassword">新密码</param>
        /// <returns>是否成功</returns>
        bool ResetPassword(int userId, string newPassword);

        /// <summary>
        /// 验证密码
        /// </summary>
        /// <param name="userId">用户ID</param>
        /// <param name="password">密码</param>
        /// <returns>是否正确</returns>
        bool ValidatePassword(int userId, string password);

        #endregion

        #region 用户角色管理

        /// <summary>
        /// 为用户分配角色
        /// </summary>
        /// <param name="userId">用户ID</param>
        /// <param name="roleId">角色ID</param>
        /// <returns>是否成功</returns>
        bool AssignRole(int userId, int roleId);

        /// <summary>
        /// 获取用户的角色信息
        /// </summary>
        /// <param name="userId">用户ID</param>
        /// <returns>角色信息</returns>
        RoleInfo? GetUserRole(int userId);

        #endregion

        #region 角色管理

        /// <summary>
        /// 添加角色
        /// </summary>
        /// <param name="roleInfo">角色信息</param>
        /// <returns>是否成功</returns>
        bool AddRole(RoleInfo roleInfo);

        /// <summary>
        /// 删除角色（软删除）
        /// </summary>
        /// <param name="roleId">角色ID</param>
        /// <returns>是否成功</returns>
        bool DeleteRole(int roleId);

        /// <summary>
        /// 硬删除角色
        /// </summary>
        /// <param name="roleId">角色ID</param>
        /// <returns>是否成功</returns>
        bool HardDeleteRole(int roleId);

        /// <summary>
        /// 更新角色信息
        /// </summary>
        /// <param name="roleInfo">角色信息</param>
        /// <returns>是否成功</returns>
        bool UpdateRole(RoleInfo roleInfo);

        /// <summary>
        /// 根据ID获取角色
        /// </summary>
        /// <param name="roleId">角色ID</param>
        /// <returns>角色信息</returns>
        RoleInfo? GetRoleById(int roleId);

        /// <summary>
        /// 根据角色名获取角色
        /// </summary>
        /// <param name="roleName">角色名</param>
        /// <returns>角色信息</returns>
        RoleInfo? GetRoleByName(string roleName);

        /// <summary>
        /// 获取所有角色（不包含软删除）
        /// </summary>
        /// <returns>角色列表</returns>
        List<RoleInfo> GetAllRoles();

        /// <summary>
        /// 获取所有角色（包含软删除）
        /// </summary>
        /// <returns>角色列表</returns>
        List<RoleInfo> GetAllRolesIncludeDeleted();

        /// <summary>
        /// 检查角色名是否存在
        /// </summary>
        /// <param name="roleName">角色名</param>
        /// <returns>是否存在</returns>
        bool IsRoleNameExists(string roleName);

        /// <summary>
        /// 恢复已删除的角色
        /// </summary>
        /// <param name="roleId">角色ID</param>
        /// <returns>是否成功</returns>
        bool RestoreRole(int roleId);

        /// <summary>
        /// 检查角色是否被使用
        /// </summary>
        /// <param name="roleId">角色ID</param>
        /// <returns>是否被使用</returns>
        bool IsRoleInUse(int roleId);

        #endregion

        #region 权限设置

        /// <summary>
        /// 设置角色的Recipe权限
        /// </summary>
        /// <param name="roleId">角色ID</param>
        /// <param name="enable">是否启用</param>
        /// <returns>是否成功</returns>
        bool SetRecipePermission(int roleId, bool enable);

        /// <summary>
        /// 设置角色的历史记录权限
        /// </summary>
        /// <param name="roleId">角色ID</param>
        /// <param name="enable">是否启用</param>
        /// <returns>是否成功</returns>
        bool SetHistoryPermission(int roleId, bool enable);

        /// <summary>
        /// 设置角色的手动操作权限
        /// </summary>
        /// <param name="roleId">角色ID</param>
        /// <param name="enable">是否启用</param>
        /// <returns>是否成功</returns>
        bool SetManualPermission(int roleId, bool enable);

        /// <summary>
        /// 设置角色的配置权限
        /// </summary>
        /// <param name="roleId">角色ID</param>
        /// <param name="enable">是否启用</param>
        /// <returns>是否成功</returns>
        bool SetConfigPermission(int roleId, bool enable);

        /// <summary>
        /// 批量设置角色权限
        /// </summary>
        /// <param name="roleId">角色ID</param>
        /// <param name="enableRecipe">Recipe权限</param>
        /// <param name="enableHistory">历史记录权限</param>
        /// <param name="enableManual">手动操作权限</param>
        /// <param name="enableConfig">配置权限</param>
        /// <returns>是否成功</returns>
        bool SetPermissions(int roleId, bool enableRecipe, bool enableHistory, bool enableManual, bool enableConfig);

        #endregion

        #region 权限检查（基于用户ID）

        /// <summary>
        /// 检查用户是否有Recipe权限
        /// </summary>
        /// <param name="userId">用户ID</param>
        /// <returns>是否有权限</returns>
        bool HasRecipePermission(int userId);

        /// <summary>
        /// 检查用户是否有历史记录权限
        /// </summary>
        /// <param name="userId">用户ID</param>
        /// <returns>是否有权限</returns>
        bool HasHistoryPermission(int userId);

        /// <summary>
        /// 检查用户是否有手动操作权限
        /// </summary>
        /// <param name="userId">用户ID</param>
        /// <returns>是否有权限</returns>
        bool HasManualPermission(int userId);

        /// <summary>
        /// 检查用户是否有配置权限
        /// </summary>
        /// <param name="userId">用户ID</param>
        /// <returns>是否有权限</returns>
        bool HasConfigPermission(int userId);

        /// <summary>
        /// 获取用户的所有权限
        /// </summary>
        /// <param name="userId">用户ID</param>
        /// <returns>权限信息</returns>
        PermissionInfo? GetUserPermissions(int userId);

        #endregion

        #region 用户信息更新

        /// <summary>
        /// 更新用户信息
        /// </summary>
        /// <param name="userInfo">用户信息</param>
        /// <returns>是否成功</returns>
        bool UpdateUser(UserInfo userInfo);

        /// <summary>
        /// 根据用户ID更新用户信息
        /// </summary>
        /// <param name="userId">用户ID</param>
        /// <param name="updateAction">更新操作</param>
        /// <returns>是否成功</returns>
        bool UpdateUserById(int userId, Action<UserInfo> updateAction);

        /// <summary>
        /// 根据用户名更新用户信息
        /// </summary>
        /// <param name="userName">用户名</param>
        /// <param name="updateAction">更新操作</param>
        /// <returns>是否成功</returns>
        bool UpdateUserByName(string userName, Action<UserInfo> updateAction);

        /// <summary>
        /// 更新用户的用户名和密码
        /// </summary>
        /// <param name="userId">用户ID</param>
        /// <param name="newUserName">新用户名</param>
        /// <param name="newPassword">新密码</param>
        /// <returns>是否成功</returns>
        bool UpdateUserCredentials(int userId, string newUserName, string newPassword);

        /// <summary>
        /// 更新用户的用户名和密码（根据用户名）
        /// </summary>
        /// <param name="currentUserName">当前用户名</param>
        /// <param name="newUserName">新用户名</param>
        /// <param name="newPassword">新密码</param>
        /// <returns>是否成功</returns>
        bool UpdateUserCredentialsByName(string currentUserName, string newUserName, string newPassword);

        #endregion

        #region 用户和角色同时更新

        /// <summary>
        /// 同时更新用户信息和角色信息
        /// </summary>
        /// <param name="userInfo">用户信息</param>
        /// <returns>是否成功</returns>
        bool UpdateUserWithRole(UserInfo userInfo);

        /// <summary>
        /// 根据用户ID同时更新用户信息和角色信息
        /// </summary>
        /// <param name="userId">用户ID</param>
        /// <param name="updateAction">更新操作</param>
        /// <returns>是否成功</returns>
        bool UpdateUserWithRoleById(int userId, Action<UserInfo> updateAction);

        /// <summary>
        /// 根据用户名同时更新用户信息和角色信息
        /// </summary>
        /// <param name="userName">用户名</param>
        /// <param name="updateAction">更新操作</param>
        /// <returns>是否成功</returns>
        bool UpdateUserWithRoleByName(string userName, Action<UserInfo> updateAction);

        /// <summary>
        /// 更新用户的所有信息
        /// </summary>
        /// <param name="userId">用户ID</param>
        /// <param name="userName">用户名</param>
        /// <param name="password">密码</param>
        /// <param name="enableRecipe">Recipe权限</param>
        /// <param name="enableHistory">历史记录权限</param>
        /// <param name="enableManual">手动操作权限</param>
        /// <param name="enableConfig">配置权限</param>
        /// <returns>是否成功</returns>
        bool UpdateUserAllInfo(int userId, string userName, string password,
            bool enableRecipe, bool enableHistory, bool enableManual, bool enableConfig);

        /// <summary>
        /// 更新用户的所有信息（根据用户名）
        /// </summary>
        /// <param name="currentUserName">当前用户名</param>
        /// <param name="newUserName">新用户名</param>
        /// <param name="password">密码</param>
        /// <param name="enableRecipe">Recipe权限</param>
        /// <param name="enableHistory">历史记录权限</param>
        /// <param name="enableManual">手动操作权限</param>
        /// <param name="enableConfig">配置权限</param>
        /// <returns>是否成功</returns>
        bool UpdateUserAllInfoByName(string currentUserName, string newUserName, string password,
            bool enableRecipe, bool enableHistory, bool enableManual, bool enableConfig);

        #endregion

        #region 单独更新角色权限（根据用户）

        /// <summary>
        /// 更新指定用户的所有权限
        /// </summary>
        /// <param name="userId">用户ID</param>
        /// <param name="enableRecipe">Recipe权限</param>
        /// <param name="enableHistory">历史记录权限</param>
        /// <param name="enableManual">手动操作权限</param>
        /// <param name="enableConfig">配置权限</param>
        /// <returns>是否成功</returns>
        bool UpdateUserPermissions(int userId, bool enableRecipe, bool enableHistory,
            bool enableManual, bool enableConfig);

        /// <summary>
        /// 更新指定用户名的所有权限
        /// </summary>
        /// <param name="userName">用户名</param>
        /// <param name="enableRecipe">Recipe权限</param>
        /// <param name="enableHistory">历史记录权限</param>
        /// <param name="enableManual">手动操作权限</param>
        /// <param name="enableConfig">配置权限</param>
        /// <returns>是否成功</returns>
        bool UpdateUserPermissionsByName(string userName, bool enableRecipe, bool enableHistory,
            bool enableManual, bool enableConfig);

        #endregion

        #region 当前用户权限检查（快捷方法）

        /// <summary>
        /// 检查当前用户是否有指定权限
        /// </summary>
        /// <param name="permissionType">权限类型</param>
        /// <returns>是否有权限</returns>
        bool HasPermission(PermissionType permissionType);

        /// <summary>
        /// 快速检查当前登录用户是否有Recipe权限
        /// </summary>
        /// <returns>是否有权限</returns>
        bool CanAccessRecipe();

        /// <summary>
        /// 快速检查当前登录用户是否有History权限
        /// </summary>
        /// <returns>是否有权限</returns>
        bool CanAccessHistory();

        /// <summary>
        /// 快速检查当前登录用户是否有Manual权限
        /// </summary>
        /// <returns>是否有权限</returns>
        bool CanAccessManual();

        /// <summary>
        /// 快速检查当前登录用户是否有Config权限
        /// </summary>
        /// <returns>是否有权限</returns>
        bool CanAccessConfig();

        /// <summary>
        /// 获取当前用户的所有权限
        /// </summary>
        /// <returns>权限信息</returns>
        PermissionInfo? GetCurrentUserPermissions();

        #endregion
    }
}
