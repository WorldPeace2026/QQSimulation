using System;
using System.Windows.Forms;
using Sunny.UI;
using QQSimulation.Utils;

namespace QQSimulation
{
    public partial class FrmRegister : UIForm
    {
        public FrmRegister()
        {
            InitializeComponent();
        }

        private void uiTextBox3_TextChanged(object sender, EventArgs e)
        {
        }

        private void uiButton1_Click(object sender, EventArgs e)
        {
            string user = txtUser.Text.Trim();
            string pwd = txtPwd.Text.Trim();
            string pwd2 = txtPwd2.Text.Trim();

            if (string.IsNullOrEmpty(user) || string.IsNullOrEmpty(pwd))
            {
                MessageBox.Show("账号或密码不能为空！");
                return;
            }
            if (pwd != pwd2)
            {
                MessageBox.Show("两次输入的密码不一致，请重新输入！");
                txtPwd.Text = "";
                txtPwd2.Text = "";
                return;
            }

            try
            {
                if (DbHelper.UserExists(user))
                {
                    MessageBox.Show("该账号已经被注册！");
                    txtUser.Text = "";
                    txtPwd.Text = "";
                    txtPwd2.Text = "";
                    return;
                }

                if (DbHelper.RegisterUser(user, pwd))
                {
                    MessageBox.Show("注册成功！");
                    this.Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("数据库访问报错，原因：" + ex.Message);
            }
        }
    }
}
