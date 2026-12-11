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
    public partial class Category : Form
    {
        private void loadCategory()
        {
            try
            {
                CategoryDTV.AutoGenerateColumns = true;
                CategoryDTV.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
                CategoryDTV.DataSource = DatabaseHelper.ExecuteQuery("SELECT * FROM CATEGORY");

            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading data: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }


        public Category()
        {
            InitializeComponent();
            MenuSet.ApplyMenuPermissions(this, lblRoleInfo: lblRole);
            MenuSet.BindMenuNavigation(this, this);
            

            lblDate.Text = DateTime.Now.ToString("ddd,dd/MM/yyyy");
            loadCategory();
            CategoryDTV.AllowUserToAddRows = false; 
        }

        private void Category_Load(object sender, EventArgs e)
        {
           
            CategoryDTV.DefaultCellStyle.SelectionBackColor = Color.LightGray;

            
            CategoryDTV.DefaultCellStyle.SelectionForeColor = Color.Black;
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
        private bool ValidateInput()
        {
            if (string.IsNullOrWhiteSpace(txtName.Text) || string.IsNullOrWhiteSpace(txtDes.Text))
            {
                MessageBox.Show("Please fill in all information!", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            return true;
        }
        private void Clear()
        {
            txtID.Clear();
            txtName.Clear();
            txtDes.Clear();
            txtSearch.Text = "Search...";
        }

        private void btnAdd_Click(object sender, EventArgs e)
        {
            try
            {
                if (!ValidateInput())
                {
                    return;
                }
                string query = "INSERT INTO CATEGORY (CATEGORYNAME, DESCRIPTION) VALUES (@CategoryName, @Description)";
                string connString = System.Configuration.ConfigurationManager.ConnectionStrings["MyConn"].ConnectionString;
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@CategoryName", txtName.Text.Trim());
                        cmd.Parameters.AddWithValue("@Description", txtDes.Text.Trim());
                        cmd.ExecuteNonQuery();
                    }
                }
                MessageBox.Show("Category added successfully!", "Information", MessageBoxButtons.OK, MessageBoxIcon.Information);
                loadCategory();
                Clear();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error adding data: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void CategoryDTV_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                DataGridViewRow row = CategoryDTV.Rows[e.RowIndex];
                txtID.Text = row.Cells["CATEGORYID"].Value.ToString();
                txtName.Text = row.Cells["CATEGORYNAME"].Value.ToString();
                txtDes.Text = row.Cells["DESCRIPTION"].Value.ToString();
            }
        }

        private void btnUpdate_Click(object sender, EventArgs e)
        {
            try
            {
                if (CategoryDTV.CurrentRow == null || CategoryDTV.CurrentRow.IsNewRow ||
                    CategoryDTV.CurrentRow.Cells["CATEGORYID"].Value == DBNull.Value)
                {
                    MessageBox.Show("Please select a category to update!", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                if (!ValidateInput())
                {
                    return;
                }
                int CategoryId = Convert.ToInt32(CategoryDTV.CurrentRow.Cells["CATEGORYID"].Value);
                string query = "UPDATE CATEGORY SET CATEGORYNAME = @CategoryName, DESCRIPTION = @Description WHERE CATEGORYID = @CategoryId";
                string connString = System.Configuration.ConfigurationManager.ConnectionStrings["MyConn"].ConnectionString;
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@CategoryName", txtName.Text.Trim());
                        cmd.Parameters.AddWithValue("@Description", txtDes.Text.Trim());
                        cmd.Parameters.AddWithValue("@CategoryId", CategoryId);
                        cmd.ExecuteNonQuery();
                    }
                }
                MessageBox.Show("Category updated successfully!", "Information", MessageBoxButtons.OK, MessageBoxIcon.Information);
                loadCategory();
                loadCategory();
                Clear();

            }
            catch (Exception ex)
            {
                MessageBox.Show("Error updating data: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            try
            {
                if (CategoryDTV.CurrentRow == null || CategoryDTV.CurrentRow.IsNewRow ||
                    CategoryDTV.CurrentRow.Cells["CATEGORYID"].Value == DBNull.Value)
                {
                    MessageBox.Show("Please select a category to delete!", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                DialogResult result = MessageBox.Show("Are you sure you want to delete this category?", "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (result == DialogResult.Yes)
                {
                    int CategoryId = Convert.ToInt32(CategoryDTV.CurrentRow.Cells["CATEGORYID"].Value);
                    string query = "DELETE FROM CATEGORY WHERE CATEGORYID = @CategoryId";
                    string connString = System.Configuration.ConfigurationManager.ConnectionStrings["MyConn"].ConnectionString;
                    using (SqlConnection conn = new SqlConnection(connString))
                    {
                        conn.Open();
                        using (SqlCommand cmd = new SqlCommand(query, conn))
                        {
                            cmd.Parameters.AddWithValue("@CategoryId", CategoryId);
                            cmd.ExecuteNonQuery();
                        }
                    }
                    MessageBox.Show("Category deleted successfully!", "Information", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    loadCategory();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error deleting data: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnReset_Click(object sender, EventArgs e)
        {
            Clear();
                if (CategoryDTV.CurrentRow != null && !CategoryDTV.CurrentRow.IsNewRow)
            {
                CategoryDTV.ClearSelection();
            }
            txtSearch.Text = "Search...";
            txtSearch.ForeColor = Color.Gray;
            loadCategory();
        }

        private void btnSearch_Click(object sender, EventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(txtSearch.Text) || txtSearch.Text == "Search...")
                {
                    loadCategory();
                    return;
                }
                string keyword = txtSearch.Text.Trim();
                string query = "SELECT * FROM CATEGORY WHERE CATEGORYNAME LIKE @Keyword OR DESCRIPTION LIKE @Keyword OR CATEGORYID LIKE @Keyword";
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
                            CategoryDTV.DataSource = dt;
                        }
                    }

                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error searching data: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

        }

        private void txtSearch_MaskInputRejected(object sender, MaskInputRejectedEventArgs e)
        {

        }

        private void txtSearch_TextChanged(object sender, EventArgs e)
        {
            btnSearch_Click(sender, e);
        }
    }
}
