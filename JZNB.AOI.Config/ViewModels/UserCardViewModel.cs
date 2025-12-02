using JZNB.AOI.Common;
using JZNB.AOI.Model.DbModel.Base;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;

namespace JZNB.AOI.Config.ViewModels
{
    public class UserCardViewModel : ViewModelBase
    {
		public bool IsAddCard { get; set; } = false;

        public string UserName
        {
            get { return userInfo?.UserName ?? string.Empty; }  // 添加空值检查
            set
            {
                if (userInfo != null)
                {
                    userInfo.UserName = value;
                    OnPropertyChanged();
                }
            }
        }



        private UserInfo userInfo;

		public UserInfo UserInfo
        {
			get { return userInfo; }
			set { userInfo = value; OnPropertyChanged(); }
        }


		private string svgPathData;

		public string SvgPathData
        {
            get { return svgPathData ?? string.Empty; }  // 添加空值检查
            set { svgPathData = value; OnPropertyChanged(); }
        }

		private ICommand editUser;
		/// <summary>
        /// 编辑用户
        /// </summary>
		public ICommand EditUser
        {
			get { return editUser; }
			set { editUser = value; }
		}

        private ICommand deldateUser;
		/// <summary>
        /// 删除用户
        /// </summary>
        public ICommand DeldateUser
        {
            get { return deldateUser; }
            set { deldateUser = value; }
        }

		private ICommand addUser;

		public ICommand AddUser
        {
			get { return addUser; }
			set { addUser = value; }
		}


	}
}
