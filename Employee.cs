using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Linq;
namespace ASM_7400
{
    public partial class Employee : Form
    {
        SqlConnection conn = new SqlConnection(@"Data Source=DESKTOP-7DHNSFK\SQLEXPRESS;Initial Catalog=ToyStore;Integrated Security=True");
        private void LoadEmployeeData()
        {
            try
            {
                EmployeeDTV.AutoGenerateColumns = true;
                EmployeeDTV.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
                EmployeeDTV.DataSource = DatabaseHelper.ExecuteQuery("SELECT * FROM EMPLOYEES");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading data: " + ex.Message, "Notification", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        public Employee()
        {
            InitializeComponent();
            lblDate.Text = DateTime.Now.ToString("ddd,dd/MM/yyyy");
            LoadEmployeeData();
            MenuSet.ApplyMenuPermissions(this, lblRoleInfo: lblRole);
            MenuSet.BindMenuNavigation(this, this);
            //MenuSet.ApplyMenuPermissions(
            //this,
            //lblRoleInfo: lblRole, 
            //managerOnlyControls: new Control[] { }
            //);
        }

        private void lblDate_Click(object sender, EventArgs e)
        {

        }

        private void txtSearch_Enter(object sender, EventArgs e)
        {
            if (txtSearch.Text == "Search...")
            {
                txtSearch.Text = "";              
                txtSearch.ForeColor = Color.Black; 
            }
        }

        private void txtSearch_Leave(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtSearch.Text))
            {
                txtSearch.Text = "Search...";     
                txtSearch.ForeColor = Color.Gray; 
            }
        }

        private void Employee_Load(object sender, EventArgs e)
        {
           
            EmployeeDTV.DefaultCellStyle.SelectionBackColor = Color.LightGray;

            
            EmployeeDTV.DefaultCellStyle.SelectionForeColor = Color.Black;
        }
        private bool ValidatEmployeeInput()
        {
            if (string.IsNullOrWhiteSpace(txtEmpName.Text) ||
                string.IsNullOrWhiteSpace(txtEmpPhone.Text) ||
                string.IsNullOrWhiteSpace(txtEmpEmail.Text) ||
                string.IsNullOrWhiteSpace(cboEmpRole.Text) 
               )
            {
                MessageBox.Show("Please fill in all required information!", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            string phone = txtEmpPhone.Text.Trim();
            if (phone.Length < 10 || phone.Length > 11 || !phone.All(char.IsDigit))
            {
                MessageBox.Show("Invalid phone number!. Phone number must be between 10 and 11 digits long",
                    "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            if (!phone.StartsWith("0"))
            {
                MessageBox.Show("Invalid phone number! Phone number must start with the digit 0",
                    "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            string email = txtEmpEmail.Text.Trim();
            if (!email.EndsWith("@gmail.com") || email.Length < 10)
            {
                MessageBox.Show("Invalid email format! Email must end with @gmail.com and have a minimum length of 10 characters",
                    "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            
            
            return true;
        }
        private void Clear()
        {
            txtID.Clear();
            txtEmpName.Clear();
            txtEmpPhone.Clear();
            txtEmpEmail.Clear();
            txtSearch.Clear();
            cboEmpRole.SelectedIndex = -1;
        }
        private void button9_Click(object sender, EventArgs e)
        {
              try
    {
       
        if (!ValidatEmployeeInput()) return;

        
        string query = @"INSERT INTO EMPLOYEES
                         (FULLNAME, PHONE, EMAIL, ROLE)
                         VALUES (@Name, @Phone, @Email, @Role)";

        string connString = ConfigurationManager
            .ConnectionStrings["MyConn"].ConnectionString;

        using (SqlConnection conn = new SqlConnection(connString))
        {
            conn.Open();

            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@Name", txtEmpName.Text.Trim());
                cmd.Parameters.AddWithValue("@Phone", txtEmpPhone.Text.Trim());
                cmd.Parameters.AddWithValue("@Email", txtEmpEmail.Text.Trim());
                cmd.Parameters.AddWithValue("@Role", cboEmpRole.Text.Trim());

                
                int result = cmd.ExecuteNonQuery();

                if (result > 0)
                {
                            MessageBox.Show(
             "Employee added successfully!",
             "Notification",
             MessageBoxButtons.OK,
             MessageBoxIcon.Information
         );

                            LoadEmployeeData();
                    
                }
                else
                {
                    MessageBox.Show("Failed to add employee!");
                }
            }
        }
    }
    catch (Exception ex)
    {
        MessageBox.Show(
            "Error adding employee: " + ex.Message,
            "Notification",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error
        );
    }
        }

        private void EmployeeDTV_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if(e.RowIndex >= 0)
            {
                DataGridViewRow row = EmployeeDTV.Rows[e.RowIndex];
                txtID.Text = row.Cells["EMPLOYEEID"].Value.ToString();
                txtEmpName.Text = row.Cells["FULLNAME"].Value.ToString();
                txtEmpPhone.Text = row.Cells["PHONE"].Value.ToString();
                txtEmpEmail.Text = row.Cells["EMAIL"].Value.ToString();
                cboEmpRole.Text = row.Cells["ROLE"].Value.ToString();
            }

        }

        private void btnUpdate_Click(object sender, EventArgs e)
        {
            try
            {
                if (EmployeeDTV.CurrentRow == null || EmployeeDTV.CurrentRow.IsNewRow ||
                    string.IsNullOrEmpty(txtID.Text))
                {
                    MessageBox.Show("Please select an employee to update!", "Notificatio", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                if (!ValidatEmployeeInput()) return;

                int employeeID = Convert.ToInt32(txtID.Text.Trim());
                string newRole = cboEmpRole.Text.Trim();

                string connString = ConfigurationManager.ConnectionStrings["MyConn"].ConnectionString;
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();

                  
                    string queryEmp = "UPDATE EMPLOYEES SET FULLNAME = @Name, PHONE = @Phone, EMAIL = @Email, ROLE = @Role WHERE EMPLOYEEID = @ID";
                    using (SqlCommand cmdEmp = new SqlCommand(queryEmp, conn))
                    {
                        cmdEmp.Parameters.AddWithValue("@Name", txtEmpName.Text.Trim());
                        cmdEmp.Parameters.AddWithValue("@Phone", txtEmpPhone.Text.Trim());
                        cmdEmp.Parameters.AddWithValue("@Email", txtEmpEmail.Text.Trim());
                        cmdEmp.Parameters.AddWithValue("@Role", newRole);
                        cmdEmp.Parameters.AddWithValue("@ID", employeeID);
                        cmdEmp.ExecuteNonQuery();
                    }

                   
                    string queryAcc = "UPDATE ACCOUNTS SET ROLE = @Role WHERE EMPLOYEEID = @ID";
                    using (SqlCommand cmdAcc = new SqlCommand(queryAcc, conn))
                    {
                        cmdAcc.Parameters.AddWithValue("@Role", newRole);
                        cmdAcc.Parameters.AddWithValue("@ID", employeeID);
                        cmdAcc.ExecuteNonQuery();
                    }
                }

                MessageBox.Show("Employee and account have been updated successfully!", "Notification", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadEmployeeData();
                Clear();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error updating employee: " + ex.Message, "Notification", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
           
            if (string.IsNullOrWhiteSpace(txtID.Text)) 
            {
                MessageBox.Show("Please select an employee to delete!", "Notification", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            
            DialogResult dialogResult = MessageBox.Show(
                "Are you sure you want to delete employee [" + txtEmpName.Text + "]?",
                "Confirm Delete",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question
            );

            if (dialogResult == DialogResult.Yes)
            {
                try
                {
                    if (conn.State == ConnectionState.Closed)
                    {
                        conn.Open();
                    }

                    int employeeIDToDelete = Convert.ToInt32(txtID.Text.Trim());

                    
                    string queryAcc = "DELETE FROM ACCOUNTS WHERE EMPLOYEEID = @EmpID";
                    using (SqlCommand cmdAcc = new SqlCommand(queryAcc, conn))
                    {
                        cmdAcc.Parameters.AddWithValue("@EmpID", employeeIDToDelete);
                        cmdAcc.ExecuteNonQuery();
                    }

                    
                    string queryEmp = "DELETE FROM EMPLOYEES WHERE EMPLOYEEID = @EmpID";
                    using (SqlCommand cmdEmp = new SqlCommand(queryEmp, conn))
                    {
                        cmdEmp.Parameters.AddWithValue("@EmpID", employeeIDToDelete);
                        cmdEmp.ExecuteNonQuery();
                    }

                    MessageBox.Show("Employee deleted successfully!", "Notification", MessageBoxButtons.OK, MessageBoxIcon.Information);

                    
                    LoadEmployeeData(); 

                    
                    Clear();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error deleting employee: " + ex.Message, "Notification", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void btnreset_Click(object sender, EventArgs e)
        {
            Clear();
            if(EmployeeDTV.CurrentRow != null)
            {
                EmployeeDTV.ClearSelection();
            }
            txtSearch.Text ="Search...";
            txtSearch.ForeColor = Color.Gray;
            LoadEmployeeData();
        }

        private void txtSearch_MaskInputRejected(object sender, MaskInputRejectedEventArgs e)
        {

        }

        private void button13_Click(object sender, EventArgs e)
        {
            try { 
            if (string.IsNullOrWhiteSpace(txtSearch.Text) || txtSearch.Text == "Search...")
            {
                LoadEmployeeData();
                return;
            }

           
            string keyword = txtSearch.Text.Trim();
            string query = "SELECT * FROM EMPLOYEES WHERE EMPLOYEEID LIKE @Keyword OR FULLNAME LIKE @Keyword OR PHONE LIKE @Keyword OR EMAIL LIKE " +
                    "@Keyword OR ROLE LIKE @Keyword";

            string connString = System.Configuration.ConfigurationManager.ConnectionStrings["MyConn"].ConnectionString;

            using (SqlConnection conn = new SqlConnection(connString))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@Keyword", "%" + keyword + "%");
                    using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                    {
                        DataTable dt = new DataTable();
                        adapter.Fill(dt);
                        EmployeeDTV.DataSource = dt;
                    }
                }
            }
        }
            catch (Exception ex)
            {
                MessageBox.Show("Error searching employees: " + ex.Message, "Notification", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
}

        private void txtSearch_TextChanged(object sender, EventArgs e)
        {
            button13_Click(sender, e);
        }

        private void button4_Click(object sender, EventArgs e)
        {
           
        }
    }
}
