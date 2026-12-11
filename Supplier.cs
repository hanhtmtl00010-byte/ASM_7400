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
    public partial class Supplier : Form
    {
        private void LoadSupplier()
        {
            try
            {
                SupplierDTV.AutoGenerateColumns = true;
                SupplierDTV.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
                SupplierDTV.DataSource = DatabaseHelper.ExecuteQuery("SELECT * FROM SUPPLIERS");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading supplier data: " + ex.Message);
            }
        }
              public Supplier()
        {
            InitializeComponent();
            lblDate.Text = DateTime.Now.ToString("ddd,dd/MM/yyyy");
            LoadSupplier();
            SupplierDTV.AllowUserToAddRows = false;
            MenuSet.ApplyMenuPermissions(this, lblRoleInfo: null);
            MenuSet.BindMenuNavigation(this, this);
            MenuSet.ApplyMenuPermissions(
            this,
            lblRoleInfo: lblRole, 
            managerOnlyControls: new Control[] { }
            );
        }

        private void Supplier_Load(object sender, EventArgs e)
        {
             
            SupplierDTV.DefaultCellStyle.SelectionBackColor = Color.LightGray;

            
            SupplierDTV.DefaultCellStyle.SelectionForeColor = Color.Black;
        }

        private void txtSearch_Enter(object sender, EventArgs e)
        {
            if(txtSearch.Text == "Search...")
            {
                txtSearch.Text = "";
                txtSearch.ForeColor = Color.Black;
            }
        }

        private void txtSearch_Leave(object sender, EventArgs e)
        {
            if(string.IsNullOrWhiteSpace(txtSearch.Text))
            {
                txtSearch.Text = "Search...";
                txtSearch.ForeColor = Color.Gray;
            }

        }
        private bool ValidateInput()
        {
            if(string.IsNullOrWhiteSpace(txtName.Text) || string.IsNullOrWhiteSpace(txtContactName.Text) ||
                string.IsNullOrWhiteSpace(txtPhone.Text) || string.IsNullOrWhiteSpace(txtAddress.Text) || string.IsNullOrWhiteSpace(txtEmail.Text))
            {
                MessageBox.Show("Please fill in all required information", "Information", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            } 
            string phone = txtPhone.Text.Trim();
            if( phone.Length < 10 || phone.Length > 11)
            {
                MessageBox.Show("Invalid phone number. Please enter a phone number with 10 to 11 digits", "Format Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtPhone.Focus();
                return false;
            }
            if( !phone.StartsWith("0"))
            {
                MessageBox.Show("Phone number must start with 0", "Format Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtPhone.Focus();
                return false;
            }
            if (phone.Any(c => !char.IsDigit(c)))
            {
                MessageBox.Show("Phone number can only contain digits", "Format Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtPhone.Focus();
                return false;
            }
            string email = txtEmail.Text.Trim();
            if(!email.EndsWith("@gmail.com") || email.Length < 10)
            {
                MessageBox.Show("Invalid email format. Please enter a valid email address (e.g., abc@gmail.com)", "Format Error", 
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtEmail.Focus();
                return false;
            }

            return true;
        }
        private void Clear()
        {
            txtID.Clear();
            txtName.Clear(); 
            txtPhone.Clear();
            txtAddress.Clear();
            txtContactName.Clear();
            txtEmail.Clear();
            txtSearch.Text = "Search...";
        }
        private void btnAdd_Click(object sender, EventArgs e)
        {
            try
            {
                if(!ValidateInput())
                {
                    return;
                }
                string query = "INSERT INTO SUPPLIERS (SUPPLIERSNAME, CONTACTNAME, PHONE , EMAIL, ADDRESS) "
                    + "VALUES (@SupplierName, @ContactName, @Phone, @Email, @Address)";
                string connString = System.Configuration.ConfigurationManager.ConnectionStrings["MyConn"].ConnectionString;
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@SupplierName", txtName.Text.Trim());
                        cmd.Parameters.AddWithValue("@ContactName", txtContactName.Text.Trim());
                        cmd.Parameters.AddWithValue("@Phone", txtPhone.Text.Trim());
                        cmd.Parameters.AddWithValue("@Email", txtEmail.Text.Trim());
                        cmd.Parameters.AddWithValue("@Address", txtAddress.Text.Trim());
                        cmd.ExecuteNonQuery();
                    }
                    
                }
                MessageBox.Show("Supplier added successfully", "Information", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadSupplier();
                Clear();

            }
            catch(Exception ex)
            {
                MessageBox.Show("Error occurred while adding data: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SupplierDTV_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                DataGridViewRow row = SupplierDTV.Rows[e.RowIndex];
                txtID.Text = row.Cells["SUPPLIERID"].Value.ToString();
                txtName.Text = row.Cells["SUPPLIERSNAME"].Value.ToString();
                txtContactName.Text = row.Cells["CONTACTNAME"].Value.ToString();
                txtPhone.Text = row.Cells["PHONE"].Value.ToString();
                txtEmail.Text = row.Cells["EMAIL"].Value.ToString();
                txtAddress.Text = row.Cells["ADDRESS"].Value.ToString(); 
            }
        }

        private void btnUpdate_Click(object sender, EventArgs e)
        {
            try
            {
                if( SupplierDTV.CurrentRow == null || SupplierDTV.CurrentRow.IsNewRow ||
                    SupplierDTV.CurrentRow.Cells["SUPPLIERID"].Value == DBNull.Value)
                {
                    MessageBox.Show("Please select a supplier to update", "Information", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                if (string.IsNullOrWhiteSpace(txtName.Text) || string.IsNullOrWhiteSpace(txtPhone.Text) || string.IsNullOrWhiteSpace(txtEmail.Text)
                    || string.IsNullOrWhiteSpace(txtContactName.Text) || string.IsNullOrWhiteSpace(txtAddress.Text))
                {
                    MessageBox.Show("Please fill in all required information", "Information", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                if (!ValidateInput()) return;
                int SupplierID = Convert.ToInt32(SupplierDTV.CurrentRow.Cells["SUPPLIERID"].Value);
                string query = "UPDATE SUPPLIERS SET SUPPLIERSNAME = @SupplierName , CONTACTNAME = @contactName, PHONE = @Phone, ADDRESS = @Address, EMAIL = @Email " +
                    "WHERE SUPPLIERID = @SupplierID";
                string connString = System.Configuration.ConfigurationManager.ConnectionStrings["MyConn"].ConnectionString;
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@SupplierName", txtName.Text.Trim());
                        cmd.Parameters.AddWithValue("@ContactName", txtContactName.Text.Trim());
                        cmd.Parameters.AddWithValue("@Phone", txtPhone.Text.Trim());
                        cmd.Parameters.AddWithValue("@Email", txtEmail.Text.Trim());
                        cmd.Parameters.AddWithValue("@Address", txtAddress.Text.Trim());
                        cmd.Parameters.AddWithValue("@SupplierID", SupplierID);
                        cmd.ExecuteNonQuery();
                    }
                }
                MessageBox.Show("Supplier updated successfully", "Information", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadSupplier();
                
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error occurred while updating data: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            try
            {
                if (SupplierDTV.CurrentRow == null || SupplierDTV.CurrentRow.IsNewRow
                    || SupplierDTV.CurrentRow.Cells["SUPPLIERID"].Value == DBNull.Value
                    || string.IsNullOrWhiteSpace(SupplierDTV.CurrentRow.Cells["SUPPLIERID"].Value.ToString()))
                {
                    MessageBox.Show("Please select a supplier to delete", "Information", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                DialogResult result = MessageBox.Show("Are you sure you want to delete this supplier?", "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (result == DialogResult.No)
                {
                    return;
                }
                int supplierID = Convert.ToInt32(SupplierDTV.CurrentRow.Cells["SUPPLIERID"].Value);
                string query = "DELETE FROM SUPPLIERS WHERE SUPPLIERID = @SupplierID";
                string connString = System.Configuration.ConfigurationManager.ConnectionStrings["MyConn"].ConnectionString;
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@SupplierID", supplierID);
                        cmd.ExecuteNonQuery();
                    }
                }
                MessageBox.Show("Supplier deleted successfully", "Information", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error occurred while deleting data: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnReset_Click(object sender, EventArgs e)
        {
            Clear();
            if (SupplierDTV.CurrentRow != null)
            {
                SupplierDTV.ClearSelection();
            }
            txtSearch.Text = "Search...";
            txtSearch.ForeColor = Color.Gray;
            LoadSupplier();
        }

        private void btnSearch_Click(object sender, EventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(txtSearch.Text) || txtSearch.Text == "Search...")
                {
                    LoadSupplier();
                    return;
                }
                string keyword = txtSearch.Text.Trim();
                string query = "SELECT * FROM SUPPLIERS WHERE SUPPLIERID LIKE @Keyword OR SUPPLIERSNAME LIKE @Keyword OR CONTACTNAME LIKE " +
                    "@Keyword OR PHONE LIKE @Keyword OR EMAIL LIKE @Keyword OR ADDRESS LIKE @Keyword";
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
                            SupplierDTV.DataSource = dt;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error occurred while searching data: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void txtSearch_TextChanged(object sender, EventArgs e)
        {
            btnSearch_Click(sender, e);
        }
    }
}