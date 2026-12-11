using System;
using System.Windows.Forms;
using Sunny.UI;
using QQSimulation.Utils;

namespace QQSimulation
{
    public partial class FrmLogin : UIForm
    {
        public FrmLogin()
        {
            InitializeComponent();
        }

        private void skinTextBox2_Paint(object sender, PaintEventArgs e)
        {
        }

        private void btnLogin_Click(object sender, EventArgs e)
        {
        }

        private void FrmLogin_Load(object sender, EventArgs e)
        {
        }

        private void uiButton1_Click(object sender, EventArgs e)
        {
            string user = txt_User.Text.Trim();
            string pwd = txt_Pwd.Text.Trim();
            if (string.IsNullOrEmpty(user) || string.IsNullOrEmpty(pwd))
            {
                MessageBox.Show("账号或密码不能为空！");
                return;
            }

            try
            {
                if (DbHelper.VerifyUserCredentials(user, pwd))
                {
                    FrmMain frmMain = new FrmMain(user);
                    this.Hide();
                    frmMain.FormClosed += (s, args) => this.Close();
                    frmMain.Show();
                }
                else
                {
                    MessageBox.Show("账号或密码错误，请核对后重试。");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("数据库连接失败，原因：" + ex.Message);
            }
        }

        private void uiButton2_Click(object sender, EventArgs e)
        {
            using (FrmRegister frmReg = new FrmRegister())
            {
                frmReg.ShowDialog();
            }
        }
    }
}
