using JZNB.AOI.Common;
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

        private string userName;

		public string UserName
        {
			get { return userName; }
			set { userName = value; OnPropertyChanged(); }
		}

		private UserLevel userLevel;

		public UserLevel UserLevel
        {
			get { return userLevel; }
			set { userLevel = value; }
		}


		private string svgPathData;

		public string SvgPathData
        {
			get { return svgPathData; }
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
