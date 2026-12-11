using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ASM_7400
{
    
    public partial class Accout : Form
    {
        private string ConnString => ConfigurationManager.ConnectionStrings["MyConn"].ConnectionString;
        public Accout()
        {
            InitializeComponent();
            MenuSet.ApplyMenuPermissions(this, lblRoleInfo: lblRole);
            MenuSet.BindMenuNavigation(this, this);
           
            if (lblDate != null)
            {
                lblDate.Text = DateTime.Now.ToString("ddd,dd/MM/yyyy");
            }
            txtAccID.ReadOnly = true;
            txtEmpID.ReadOnly = true;

            LoadAccountData();
            LoadNextEmployeeID();
            LoadNextIDs();
        }
        private void LoadNextIDs()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(ConnString))
                {
                    conn.Open();

                    // 1. Lấy Account ID tiếp theo (dùng IDENT_CURRENT nếu ACCOUNTID là IDENTITY)
                    string queryAcc = "SELECT ISNULL(MAX(ACCOUNTID), 0) + 1 FROM dbo.ACCOUNTS";
                    using (SqlCommand cmdAcc = new SqlCommand(queryAcc, conn))
                    {
                        txtAccID.Text = cmdAcc.ExecuteScalar().ToString();
                    }

                    // 2. Lấy Employee ID tiếp theo chưa có tài khoản + Role tương ứng
                    string queryEmp = @"SELECT TOP 1 EMPLOYEEID, ROLE 
                                FROM dbo.EMPLOYEES 
                                WHERE EMPLOYEEID NOT IN (SELECT EMPLOYEEID FROM dbo.ACCOUNTS)
                                ORDER BY EMPLOYEEID ASC";
                    using (SqlCommand cmdEmp = new SqlCommand(queryEmp, conn))
                    using (SqlDataReader reader = cmdEmp.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            txtEmpID.Text = reader["EMPLOYEEID"].ToString();
                            cboRole.Text = reader["ROLE"].ToString();
                        }
                        else
                        {
                            txtEmpID.Text = "";
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading next IDs: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void Accout_Load(object sender, EventArgs e)
        {
            AccountDTV.DefaultCellStyle.SelectionBackColor = Color.LightGray;
            AccountDTV.DefaultCellStyle.SelectionForeColor = Color.Black;
        }
        private void LoadAccountData()
        {
            try
            {
                string query = @"SELECT ACCOUNTID, EMPLOYEEID, USERNAME, PASSWORD, ROLE
                                 FROM dbo.ACCOUNTS
                                 ORDER BY ACCOUNTID";

                using (SqlConnection conn = new SqlConnection(ConnString))
                using (SqlDataAdapter adapter = new SqlDataAdapter(query, conn))
                {
                    DataTable dt = new DataTable();
                    adapter.Fill(dt);
                    AccountDTV.AutoGenerateColumns = true;
                    AccountDTV.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
                    AccountDTV.DataSource = dt;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading account data: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private bool ValidateAccountInput(bool isUpdate)
        {
            if (string.IsNullOrWhiteSpace(txtEmpID.Text) ||
                string.IsNullOrWhiteSpace(txtUser.Text) ||
                string.IsNullOrWhiteSpace(txtPass.Text) ||
                string.IsNullOrWhiteSpace(cboRole.Text))
            {
                MessageBox.Show("Please fill in EMPLOYEEID, USERNAME, PASSWORD, and ROLE!", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            if (!int.TryParse(txtEmpID.Text.Trim(), out int empId) || empId <= 0)
            {
                MessageBox.Show("EMPLOYEEID must be a valid integer!", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            if (isUpdate && (!int.TryParse(txtAccID.Text.Trim(), out int accId) || accId <= 0))
            {
                MessageBox.Show("Please select an account to update!", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            return true;
        }

        private void ClearFields()
        {
            txtAccID.Clear();
            txtEmpID.Clear();
            txtUser.Clear();
            txtPass.Clear();
            cboRole.SelectedIndex = -1;
            txtSearch.Text = "Search...";
            txtSearch.ForeColor = Color.Gray;
            LoadNextEmployeeID();
            LoadNextIDs();
        }

        private void AccountDTV_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;

            DataGridViewRow row = AccountDTV.Rows[e.RowIndex];
            txtAccID.Text = row.Cells["ACCOUNTID"].Value?.ToString() ?? "";
            txtEmpID.Text = row.Cells["EMPLOYEEID"].Value?.ToString() ?? "";
            txtUser.Text = row.Cells["USERNAME"].Value?.ToString() ?? "";
            txtPass.Text = row.Cells["PASSWORD"].Value?.ToString() ?? "";
            cboRole.Text = row.Cells["ROLE"].Value?.ToString() ?? "";
        }

        private void btnAdd_Click(object sender, EventArgs e)
        {
            try
            {
                if (!ValidateAccountInput(isUpdate: false)) return;

                string query = @"INSERT INTO dbo.ACCOUNTS (EMPLOYEEID, USERNAME, PASSWORD, ROLE)
                                 VALUES (@EmployeeID, @Username, @Password, @Role)";

                using (SqlConnection conn = new SqlConnection(ConnString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@EmployeeID", Convert.ToInt32(txtEmpID.Text.Trim()));
                        cmd.Parameters.AddWithValue("@Username", txtUser.Text.Trim());
                        cmd.Parameters.AddWithValue("@Password", txtPass.Text);
                        cmd.Parameters.AddWithValue("@Role", cboRole.Text.Trim());
                        cmd.ExecuteNonQuery();
                    }
                }

                MessageBox.Show("Account added successfully!", "Information", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadAccountData();
                LoadNextEmployeeID();
                LoadNextIDs();
                ClearFields();
            }
            catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                MessageBox.Show("USERNAME already exists! Please enter a different username.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (SqlException ex) when (ex.Number == 547)
            {
                MessageBox.Show("EMPLOYEEID does not exist in the EMPLOYEES table!", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error adding account: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void LoadNextEmployeeID()
        {
            try
            {
                string query = @"SELECT TOP 1 EMPLOYEEID, ROLE 
                         FROM dbo.EMPLOYEES 
                         WHERE EMPLOYEEID NOT IN (SELECT EMPLOYEEID FROM dbo.ACCOUNTS)
                         ORDER BY EMPLOYEEID ASC";

                using (SqlConnection conn = new SqlConnection(ConnString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            txtEmpID.Text = reader["EMPLOYEEID"].ToString();
                            cboRole.Text = reader["ROLE"].ToString(); // Tự nhảy luôn Role
                        }
                        else
                        {
                            txtEmpID.Clear();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading next Employee ID: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnUpdate_Click(object sender, EventArgs e)
        {
            try
            {
                if (AccountDTV.CurrentRow == null || AccountDTV.CurrentRow.IsNewRow)
                {
                    MessageBox.Show("Please select an account to update!", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                if (!ValidateAccountInput(isUpdate: true)) return;

                int accountId = Convert.ToInt32(txtAccID.Text.Trim());
                int employeeId = Convert.ToInt32(txtEmpID.Text.Trim());
                string newRole = cboRole.Text.Trim();

                using (SqlConnection conn = new SqlConnection(ConnString))
                {
                    conn.Open();

                    string queryAcc = @"UPDATE dbo.ACCOUNTS
                                       SET EMPLOYEEID = @EmployeeID,
                                           USERNAME = @Username,
                                           PASSWORD = @Password,
                                           ROLE = @Role
                                       WHERE ACCOUNTID = @AccountID";

                    using (SqlCommand cmdAcc = new SqlCommand(queryAcc, conn))
                    {
                        cmdAcc.Parameters.AddWithValue("@EmployeeID", employeeId);
                        cmdAcc.Parameters.AddWithValue("@Username", txtUser.Text.Trim());
                        cmdAcc.Parameters.AddWithValue("@Password", txtPass.Text);
                        cmdAcc.Parameters.AddWithValue("@Role", newRole);
                        cmdAcc.Parameters.AddWithValue("@AccountID", accountId);
                        cmdAcc.ExecuteNonQuery();
                    }

                    string queryEmp = @"UPDATE dbo.EMPLOYEES
                                       SET ROLE = @Role
                                       WHERE EMPLOYEEID = @EmployeeID";

                    using (SqlCommand cmdEmp = new SqlCommand(queryEmp, conn))
                    {
                        cmdEmp.Parameters.AddWithValue("@Role", newRole);
                        cmdEmp.Parameters.AddWithValue("@EmployeeID", employeeId);
                        cmdEmp.ExecuteNonQuery();
                    }
                }

                MessageBox.Show("Account updated successfully!", "Information", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadAccountData();
                LoadNextEmployeeID();
                LoadNextIDs();
                ClearFields();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error updating account: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtAccID.Text))
            {
                MessageBox.Show("Please select an account to delete!", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DialogResult confirm = MessageBox.Show(
                "Are you sure you want to delete the account [" + txtUser.Text + "]?",
                "Confirm Delete ",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question
            );

            if (confirm != DialogResult.Yes) return;

            try
            {
                int accountId = Convert.ToInt32(txtAccID.Text.Trim());
                string query = "DELETE FROM dbo.ACCOUNTS WHERE ACCOUNTID = @AccountID";

                using (SqlConnection conn = new SqlConnection(ConnString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@AccountID", accountId);
                        cmd.ExecuteNonQuery();
                    }
                }

                MessageBox.Show("Account deleted successfully!", "Information", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadAccountData();
                LoadNextEmployeeID();
                LoadNextIDs();
                ClearFields();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error deleting account: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnReset_Click(object sender, EventArgs e)
        {
            ClearFields();
            AccountDTV.ClearSelection();
            LoadAccountData();
            LoadNextEmployeeID();
            LoadNextIDs();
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

        private void txtSearch_TextChanged(object sender, EventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(txtSearch.Text) || txtSearch.Text == "Search...")
                {
                    LoadAccountData();
                    return;
                }

                string keyword = txtSearch.Text.Trim();
                string query = @"SELECT ACCOUNTID, EMPLOYEEID, USERNAME, PASSWORD, ROLE
                                 FROM dbo.ACCOUNTS
                                 WHERE CAST(ACCOUNTID AS NVARCHAR) LIKE @Keyword
                                    OR CAST(EMPLOYEEID AS NVARCHAR) LIKE @Keyword
                                    OR USERNAME LIKE @Keyword
                                    OR ROLE LIKE @Keyword
                                 ORDER BY ACCOUNTID";

                using (SqlConnection conn = new SqlConnection(ConnString))
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@Keyword", "%" + keyword + "%");
                    using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                    {
                        DataTable dt = new DataTable();
                        adapter.Fill(dt);
                        AccountDTV.DataSource = dt;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error searching accounts: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
