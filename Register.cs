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

namespace ASM_7400
{
    public partial class Register : Form
    {
        SqlConnection conn = new SqlConnection(@"Data Source=DESKTOP-7DHNSFK\SQLEXPRESS;Initial Catalog=ToyStore;Integrated Security=True");
        SqlCommand cmd = new SqlCommand();
        public Register()
        {
            InitializeComponent();
        }

        private void Register_Load(object sender, EventArgs e)
        {
            txtSecretKey.Visible = false;
            pnsecret.Visible = false;
            
            if (cboRole.Items.Count == 0)
            {
                cboRole.Items.Add("Staff");
                cboRole.Items.Add("Manager");
            }
        }      
        private void btnregister_Click(object sender, EventArgs e)
        {
          
            if (string.IsNullOrWhiteSpace(txtFullName.Text) ||
                string.IsNullOrWhiteSpace(txtPassword.Text) ||
                string.IsNullOrWhiteSpace(txtConfilmPass.Text) ||
                string.IsNullOrWhiteSpace(txtUsername.Text) ||
                string.IsNullOrWhiteSpace(txtEmail.Text) ||
                cboRole.SelectedItem == null)
            {
                MessageBox.Show("Please fill in all required fields and select a Role!", "Warning", 
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
          
            if (txtPassword.Text != txtConfilmPass.Text)
            {
                MessageBox.Show("Passwords do not match!", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtConfilmPass.Clear();
                txtConfilmPass.Focus();
                return;
            }
            string selectedRole = cboRole.SelectedItem.ToString();
            if (selectedRole == "Manager")
            {
                if (txtSecretKey.Text.Trim() != "Admin@2026")
                {
                    MessageBox.Show("Invalid Manager Secret Key! Cannot create a Manager account.", "Security Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    txtSecretKey.Clear();
                    txtSecretKey.Focus();
                    return;
                }
            }

            try
            {
                if (conn.State == ConnectionState.Closed)
                {
                    conn.Open();
                }

                string queryEmp = @"INSERT INTO dbo.EMPLOYEES (FULLNAME, EMAIL, ROLE)
                            VALUES (@Name, @Email, @Role);
                            SELECT CAST(SCOPE_IDENTITY() AS INT);";

                int newEmployeeID;
                using (SqlCommand cmdEmp = new SqlCommand(queryEmp, conn))
                {
                    cmdEmp.Parameters.AddWithValue("@Name", txtFullName.Text.Trim());
                    cmdEmp.Parameters.AddWithValue("@Email", txtEmail.Text.Trim());
                    cmdEmp.Parameters.AddWithValue("@Role", selectedRole);

                    newEmployeeID = Convert.ToInt32(cmdEmp.ExecuteScalar());
                }
                string queryAcc = @"
            IF EXISTS (SELECT 1 FROM dbo.ACCOUNTS WHERE EMPLOYEEID = @EmpID)
            BEGIN
                UPDATE dbo.ACCOUNTS
                SET USERNAME = @Username,
                    PASSWORD = @Password,
                    ROLE = @Role
                WHERE EMPLOYEEID = @EmpID;
            END
            ELSE
            BEGIN
                INSERT INTO dbo.ACCOUNTS (EMPLOYEEID, USERNAME, PASSWORD, ROLE)
                VALUES (@EmpID, @Username, @Password, @Role);
            END";

                using (SqlCommand cmdAcc = new SqlCommand(queryAcc, conn))
                {
                    cmdAcc.Parameters.AddWithValue("@EmpID", newEmployeeID);
                    cmdAcc.Parameters.AddWithValue("@Username", txtUsername.Text.Trim());
                    cmdAcc.Parameters.AddWithValue("@Password", txtPassword.Text.Trim());
                    cmdAcc.Parameters.AddWithValue("@Role", selectedRole);
                    cmdAcc.ExecuteNonQuery();
                }

                MessageBox.Show("Account registered successfully with role [" + selectedRole + "]!", "Notification", MessageBoxButtons.OK, MessageBoxIcon.Information);
                this.Hide();
                Login loginForm = new Login();
                loginForm.Show();
            }
            catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                MessageBox.Show("Username already exists, please choose another one!", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Registration error: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void Clear_Click(object sender, EventArgs e)
        {
            this.Hide();
            Login login = new Login();
            login.Show();
        }

        private void label2_Click(object sender, EventArgs e)
        {
            DialogResult result = MessageBox.Show("Are you sure you want to exit the application?", "Exit Confirmation", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (result == DialogResult.Yes)
            {
                Application.Exit();
            }
        }

        private void cboRole_SelectedIndexChanged_1(object sender, EventArgs e)
        {
            if (cboRole.SelectedItem != null)
            {
                string selectedRole = cboRole.SelectedItem.ToString();

                if (selectedRole == "Manager")
                {
                    txtSecretKey.Visible = true;
                    pnsecret.Visible = true;
                }
                else
                {
                    txtSecretKey.Visible = false;
                    pnsecret.Visible = false;
                    txtSecretKey.Clear();
                }
            }
        }

        private void txtSecretKey_Enter(object sender, EventArgs e)
        {
            if (txtSecretKey.Text == "SecretKey")
            {
                txtSecretKey.Text = "";              
                txtSecretKey.ForeColor = Color.Black; 
            }
        }
        private void txtSecretKey_Leave(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtSecretKey.Text))
            {
                txtSecretKey.Text = "SecretKey";     
                txtSecretKey.ForeColor = Color.Gray; 
            }
        }
    }
}
