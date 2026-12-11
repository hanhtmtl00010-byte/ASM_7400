using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.StartPanel;

namespace ASM_7400
{

    public partial class Login : Form
    {
        private readonly SqlConnection conn = new SqlConnection(
                    @"Data Source=DESKTOP-7DHNSFK\SQLEXPRESS;Initial Catalog=ToyStore;Integrated Security=True;TrustServerCertificate=True");

        public Login()
        {
            InitializeComponent();
        }

        private void panel1_Paint(object sender, PaintEventArgs e)
        {
        }

        private void Login_Load(object sender, EventArgs e)
        {
        }

        private void button1_Click(object sender, EventArgs e)
        {
            try
            {
                string username = txtUsername.Text.Trim();
                string password = txtPass.Text.Trim();

                if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
                {
                    MessageBox.Show(
     "Please enter both username and password!",
     "Warning",
     MessageBoxButtons.OK,
     MessageBoxIcon.Warning);
                    return;
                }

                if (conn.State == ConnectionState.Closed)
                {
                    conn.Open();
                }

                string sql = @"
                    SELECT a.EMPLOYEEID, e.FULLNAME, a.ROLE
                    FROM dbo.ACCOUNTS a
                    INNER JOIN dbo.EMPLOYEES e ON a.EMPLOYEEID = e.EMPLOYEEID
                    WHERE a.USERNAME = @username AND a.PASSWORD = @password;";

                int empId = 0;
                string fullName = "";
                string role = "Staff";
                bool loginSuccess = false;

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.Add("@username", SqlDbType.NVarChar, 100).Value = username;
                    cmd.Parameters.Add("@password", SqlDbType.NVarChar, 100).Value = password;

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            loginSuccess = true;
                            empId = reader["EMPLOYEEID"] != DBNull.Value
                                ? Convert.ToInt32(reader["EMPLOYEEID"])
                                : 0;
                            fullName = reader["FULLNAME"]?.ToString()?.Trim() ?? "";
                            role = reader["ROLE"]?.ToString()?.Trim() ?? "Staff";
                        }
                    }
                }

                if (loginSuccess)
                {
                    MenuSet.SetSession(
                        username: username,
                        role: role,
                        employeeId: empId,
                        fullName: fullName);

                    Form1.LoggedInEmployeeId = empId;
                    Form1.LoggedInUsername = username;

                    MessageBox.Show(
                        $"Login successful!\nWelcome: {fullName} ({role})",
                        "Information",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);

                    txtPass.Clear();

                    Form1 mainForm = new Form1();
                    mainForm.FormClosed += (s, args) => Application.Exit();
                    mainForm.Show();
                    this.Hide();
                }
                else
                {
                    MessageBox.Show(
                        "Invalid username or password!",
                        "Login Failed",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    txtPass.Clear();
                    txtPass.Focus();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "System error: " + ex.Message,
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void Clear_Click(object sender, EventArgs e)
        {
            Register registerForm = new Register();
            registerForm.FormClosed += (s, args) => this.Show();
            registerForm.Show();
            this.Hide();
        }

        private void label2_Click(object sender, EventArgs e)
        {
            DialogResult result = MessageBox.Show(
                "Are you sure you want to exit the application?",
                "Confirm Exit",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (result == DialogResult.Yes)
            {
                Application.Exit();
            }
        }
    }

}
