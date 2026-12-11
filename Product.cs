using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ASM_7400
{
    public partial class Product : Form
    {
        private string ConnString => ConfigurationManager.ConnectionStrings["MyConn"].ConnectionString;
        private string selectedImagePath = string.Empty;
        private readonly string ProductImagesFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ProductImages");
        
        private void LoadProductData()
        {
            string query = @"
        SELECT PRODUCTID,
               PRODUCTNAME,
               CATEGORYID,
               SUPPLIERID,
               PRICE,
               COSTPRICE,
               STOCKQUANTITY,
               [STATUS],
               DATEADDED,
               PRODUCTIMAGE
        FROM dbo.PRODUCT
        ORDER BY PRODUCTID;";

            using (SqlConnection conn = new SqlConnection(ConnString))
            using (SqlDataAdapter adapter = new SqlDataAdapter(query, conn))
            {
                DataTable dt = new DataTable();
                adapter.Fill(dt);

                foreach (DataRow row in dt.Rows)
                {
                    int stockQty = row["STOCKQUANTITY"] != DBNull.Value
                        ? Convert.ToInt32(row["STOCKQUANTITY"])
                        : 0;
                    string currentStatus = row["STATUS"]?.ToString()?.Trim() ?? "";
                    row["STATUS"] = ResolveProductStatus(stockQty, currentStatus);
                }

                ProductDTV.DataSource = null;
                ProductDTV.DataSource = dt;
            }
        }
        public Product()
        {
            InitializeComponent();
            if (panelMenu != null)
            {
                MenuSet.BindMenuNavigation(this, panelMenu);
            }

            MenuSet.ApplyFormActionPermissions(this);
            MenuSet.ApplyMenuPermissions(
                this,
                lblRoleInfo: lblRole,
                managerOnlyControls: new Control[] { }
            );

            if (lblDate != null)
            {
                lblDate.Text = DateTime.Now.ToString("ddd,dd/MM/yyyy");
            }
            if (txtProID != null)
            {
                txtProID.ReadOnly = true;
            }

            LoadCategories();
            LoadSuppliers();
            LoadStatuses();
            LoadProductData();
        }


        private void LoadCategories()
        {
            try
            {
                string query = @"SELECT MIN(CATEGORYID) AS CATEGORYID, CATEGORYNAME
                         FROM dbo.CATEGORY
                         GROUP BY CATEGORYNAME
                         ORDER BY CATEGORYNAME";

                using (SqlConnection conn = new SqlConnection(ConnString))
                using (SqlDataAdapter da = new SqlDataAdapter(query, conn))
                {
                    DataTable dt = new DataTable();
                    da.Fill(dt);

                    cboCategoryId.DataSource = null;
                    cboCategoryId.DisplayMember = "CATEGORYNAME";
                    cboCategoryId.ValueMember = "CATEGORYID";
                    cboCategoryId.DataSource = dt;
                    cboCategoryId.SelectedIndex = -1;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading categories: " + ex.Message, "Notification", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void LoadSuppliers()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(ConnString))
                using (SqlDataAdapter da = new SqlDataAdapter("SELECT SUPPLIERID, SUPPLIERSNAME FROM dbo.SUPPLIERS ORDER BY SUPPLIERSNAME", conn))
                {
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    cboSuppID.DisplayMember = "SUPPLIERSNAME";
                    cboSuppID.ValueMember = "SUPPLIERID";
                    cboSuppID.DataSource = dt;
                    cboSuppID.SelectedIndex = -1;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading suppliers: " + ex.Message, "Notification", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadStatuses()
        {
            if (cboStatus != null && cboStatus.Items.Count == 0)
            {
                cboStatus.Items.Add("Available");
                cboStatus.Items.Add("Out of Stock");
                cboStatus.Items.Add("Inactive");
            }
        }

        private string ResolveProductStatus(int stockQuantity, string selectedStatus)
        {
            // Nếu người dùng chủ động chọn Inactive thì giữ nguyên trạng thái ngừng bán
            if (string.Equals(selectedStatus, "Inactive", StringComparison.OrdinalIgnoreCase))
            {
                return "Inactive";
            }

            // Hết hàng khi tồn kho bằng 0
            if (stockQuantity <= 0)
            {
                return "Out of Stock";
            }

            // Có hàng trở lại khi tồn kho > 0
            return "Available";
        }

        private bool ValidateProductInput(bool isUpdate)
        {
            if (string.IsNullOrWhiteSpace(txtname.Text) ||
                string.IsNullOrWhiteSpace(txtCost.Text) ||
                string.IsNullOrWhiteSpace(txtSelling.Text) ||
                string.IsNullOrWhiteSpace(txtStock.Text) ||
                cboCategoryId.SelectedValue == null ||
                cboSuppID.SelectedValue == null)
            {
                MessageBox.Show("Please fill in all product information!", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            if (isUpdate && (!int.TryParse(txtProID.Text.Trim(), out int prodId) || prodId <= 0))
            {
                MessageBox.Show("Please select the product to update on the table!", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            if (!decimal.TryParse(txtCost.Text.Trim(), out decimal costPrice) || costPrice <= 0)
            {
                MessageBox.Show("Cost Price must be a number greater than 0!", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            if (!decimal.TryParse(txtSelling.Text.Trim(), out decimal sellingPrice) || sellingPrice <= 0)
            {
                MessageBox.Show("Selling Price (PRICE) must be a number greater than 0!", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            if (!int.TryParse(txtStock.Text.Trim(), out int stockQty) || stockQty < 0)
            {
                MessageBox.Show("Stock Quantity must be a non-negative integer!", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            return true;
        }
        private void ClearFields()
        {
            txtProID.Clear();
            txtname.Clear();
            txtCost.Clear();
            txtSelling.Clear();
            txtStock.Clear();
            cboCategoryId.SelectedIndex = -1;
            cboSuppID.SelectedIndex = -1;
            if (cboStatus != null) cboStatus.SelectedIndex = -1;
            dtDate.Value = DateTime.Now;

            selectedImagePath = string.Empty;
            if (picImage != null && picImage.Image != null)
            {
                picImage.Image.Dispose();
                picImage.Image = null;
            }

            txtSearch.Text = "Search...";
            txtSearch.ForeColor = Color.Gray;
        }
        private void LoadProductImageToPictureBox(string imagePath)
        {
            if (picImage == null)
                return;

            if (picImage.Image != null)
            {
                picImage.Image.Dispose();
                picImage.Image = null;
            }

            if (string.IsNullOrWhiteSpace(imagePath))
                return;

            string resolvedPath = imagePath.Trim();

            if (!File.Exists(resolvedPath))
            {
                string candidateInFolder = Path.Combine(ProductImagesFolder, resolvedPath);
                string candidateInBase = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, resolvedPath);

                if (File.Exists(candidateInFolder))
                    resolvedPath = candidateInFolder;
                else if (File.Exists(candidateInFolder + ".jpg"))
                    resolvedPath = candidateInFolder + ".jpg";
                else if (File.Exists(candidateInFolder + ".png"))
                    resolvedPath = candidateInFolder + ".png";
                else if (File.Exists(candidateInBase))
                    resolvedPath = candidateInBase;
                else
                    return;
            }

            picImage.SizeMode = PictureBoxSizeMode.Zoom;
            using (var fs = new FileStream(resolvedPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var tempImg = Image.FromStream(fs))
            {
                picImage.Image = new Bitmap(tempImg);
            }
        }
        private void maskedTextBox3_Enter(object sender, EventArgs e)
        {
            if (txtSearch.Text == "Search...")
            {
                txtSearch.Text = "";              // Xóa chữ "Search..." đi
                txtSearch.ForeColor = Color.Black; // Chuyển chữ sang màu đen để gõ
            }
        }

        private void txtSearch_Leave(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtSearch.Text))
            {
                txtSearch.Text = "Search...";     // Trả lại chữ mẫu ban đầu
                txtSearch.ForeColor = Color.Gray; // Chuyển lại thành màu xám mờ
            }
        }

        private void textBox3_TextChanged(object sender, EventArgs e)
        {

        }

        private void button14_Click(object sender, EventArgs e)
        {
            //OpenFileDialog openfd = new OpenFileDialog();
            //openfd.Filter = "Images only.|*.jpg;*.jpeg;*.png;*.gif;";

            //// Bắt buộc phải kiểm tra người dùng có bấm OK hay không
            //if (openfd.ShowDialog() == DialogResult.OK)
            //{
            //    // Giải phóng ảnh cũ trước khi nạp ảnh mới để ấn chọn lại không bị lỗi
            //    if (picProduct.Image != null)
            //    {
            //        picProduct.Image.Dispose();
            //        picProduct.Image = null;
            //    }

            //    // Nạp ảnh qua FileStream để không khóa file
            //    using (FileStream fs = new FileStream(openfd.FileName, FileMode.Open, FileAccess.Read))
            //    {
            //        picProduct.Image = Image.FromStream(fs);
            //    }
            //    picProduct.SizeMode = PictureBoxSizeMode.Zoom;

            //    // Lưu đường dẫn ảnh (giống dòng imagepathLabel1.Text = openfd.FileName; trong hình)
            //    imagePath = openfd.FileName;
            //}
        }

        private void button8_Click(object sender, EventArgs e)
        {

        }

        private void label21_Click(object sender, EventArgs e)
        {

        }

        private void ProductDTV_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }

        private void Product_Load(object sender, EventArgs e)
        {

        }

        private void button9_Click(object sender, EventArgs e)
        {
            try
            {
                int stockQty = Convert.ToInt32(txtStock.Text.Trim());
                string statusValue = ResolveProductStatus(stockQty, cboStatus?.Text);
                if (!ValidateProductInput(isUpdate: false))
                    return;

                if (cboCategoryId.SelectedValue == null || cboSuppID.SelectedValue == null)
                {
                    MessageBox.Show("Vui lòng chọn đầy đủ Category và Supplier!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                string insertQuery = @"
                    INSERT INTO dbo.PRODUCT
                        (PRODUCTNAME, CATEGORYID, SUPPLIERID, PRICE, COSTPRICE, STOCKQUANTITY, [STATUS], DATEADDED, PRODUCTIMAGE)
                    VALUES
                        (@Name, @CategoryID, @SupplierID, @Price, @CostPrice, @StockQty, @Status, @DateAdded, @Image);";

                using (SqlConnection conn = new SqlConnection(ConnString))
                using (SqlCommand cmd = new SqlCommand(insertQuery, conn))
                {
                    cmd.Parameters.Add("@Name", SqlDbType.NVarChar, 150).Value = txtname.Text.Trim();
                    cmd.Parameters.Add("@CategoryID", SqlDbType.Int).Value = Convert.ToInt32(cboCategoryId.SelectedValue);
                    cmd.Parameters.Add("@SupplierID", SqlDbType.Int).Value = Convert.ToInt32(cboSuppID.SelectedValue);
                    cmd.Parameters.Add("@Price", SqlDbType.Decimal).Value = Convert.ToDecimal(txtSelling.Text.Trim());
                    cmd.Parameters.Add("@CostPrice", SqlDbType.Decimal).Value = Convert.ToDecimal(txtCost.Text.Trim());
                    cmd.Parameters.Add("@StockQty", SqlDbType.Int).Value = Convert.ToInt32(txtStock.Text.Trim());
                    cmd.Parameters.Add("@DateAdded", SqlDbType.Date).Value = dtDate.Value.Date;

                    string statusText = string.IsNullOrWhiteSpace(cboStatus.Text) ? "Available" : cboStatus.Text.Trim();
                    cmd.Parameters.Add("@Status", SqlDbType.NVarChar, 50).Value = statusText;
                    cmd.Parameters.Add("@Image", SqlDbType.NVarChar, 500).Value =
                        string.IsNullOrWhiteSpace(selectedImagePath) ? (object)DBNull.Value : selectedImagePath.Trim();

                    conn.Open();
                    cmd.ExecuteNonQuery();
                }

                MessageBox.Show("Product added successfully!", "Notification", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadProductData();
                ClearFields();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error adding product: " + ex.Message, "Notification", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void button11_Click(object sender, EventArgs e)
        {
            try

            {
                int stockQty = Convert.ToInt32(txtStock.Text.Trim());
               
                if (ProductDTV.CurrentRow == null || ProductDTV.CurrentRow.IsNewRow)
                {
                    MessageBox.Show("Please select the product to update on the table!", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (!ValidateProductInput(isUpdate: true))
                    return;

                if (!int.TryParse(txtProID.Text.Trim(), out int productId))
                {
                    MessageBox.Show("Invalid Product ID!", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (cboCategoryId.SelectedValue == null || cboSuppID.SelectedValue == null)
                {
                    MessageBox.Show("Please select both Category and Supplier!", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                string statusValue = string.IsNullOrWhiteSpace(cboStatus.Text) ? "Available" : cboStatus.Text.Trim();

                string updateQuery = @"
                    UPDATE dbo.PRODUCT
                    SET PRODUCTNAME = @Name,
                        CATEGORYID = @CategoryID,
                        SUPPLIERID = @SupplierID,
                        PRICE = @Price,
                        COSTPRICE = @CostPrice,
                        STOCKQUANTITY = @StockQty,
                        [STATUS] = @Status,
                        DATEADDED = @DateAdded,
                        PRODUCTIMAGE = @Image
                    WHERE PRODUCTID = @ProductID;";

                using (SqlConnection conn = new SqlConnection(ConnString))
                using (SqlCommand cmd = new SqlCommand(updateQuery, conn))
                {
                    cmd.Parameters.Add("@Name", SqlDbType.NVarChar, 150).Value = txtname.Text.Trim();
                    cmd.Parameters.Add("@CategoryID", SqlDbType.Int).Value = Convert.ToInt32(cboCategoryId.SelectedValue);
                    cmd.Parameters.Add("@SupplierID", SqlDbType.Int).Value = Convert.ToInt32(cboSuppID.SelectedValue);
                    cmd.Parameters.Add("@Price", SqlDbType.Decimal).Value = Convert.ToDecimal(txtSelling.Text.Trim());
                    cmd.Parameters.Add("@CostPrice", SqlDbType.Decimal).Value = Convert.ToDecimal(txtCost.Text.Trim());
                    cmd.Parameters.Add("@StockQty", SqlDbType.Int).Value = Convert.ToInt32(txtStock.Text.Trim());
                    cmd.Parameters.Add("@Status", SqlDbType.NVarChar, 50).Value = statusValue;
                    cmd.Parameters.Add("@DateAdded", SqlDbType.Date).Value = dtDate.Value.Date;
                    cmd.Parameters.Add("@Image", SqlDbType.NVarChar, 500).Value =
                        string.IsNullOrWhiteSpace(selectedImagePath) ? (object)DBNull.Value : selectedImagePath.Trim();
                    cmd.Parameters.Add("@ProductID", SqlDbType.Int).Value = productId;

                    conn.Open();
                    int rowsAffected = cmd.ExecuteNonQuery();

                    if (rowsAffected == 0)
                    {
                        MessageBox.Show("No product found to update!", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                }

                MessageBox.Show("Product updated successfully!", "Notification", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadProductData();
                ClearFields();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error updating product: " + ex.Message, "Notification", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void button12_Click(object sender, EventArgs e)
        {
            try
            {
                int productId = 0;

                if (!string.IsNullOrWhiteSpace(txtProID.Text) && int.TryParse(txtProID.Text.Trim(), out int idFromBox))
                {
                    productId = idFromBox;
                }
                else if (ProductDTV.CurrentRow != null && !ProductDTV.CurrentRow.IsNewRow &&
                         int.TryParse(ProductDTV.CurrentRow.Cells["PRODUCTID"].Value?.ToString(), out int idFromGrid))
                {
                    productId = idFromGrid;
                }
                else
                {
                    MessageBox.Show("Please select the product to delete on the table!", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                DialogResult confirm = MessageBox.Show(
                    $"Are you sure you want to delete the product with ID = {productId}?",
                    "Confirm Delete",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (confirm != DialogResult.Yes)
                    return;

                string deleteQuery = "DELETE FROM dbo.PRODUCT WHERE PRODUCTID = @ProductID;";

                using (SqlConnection conn = new SqlConnection(ConnString))
                using (SqlCommand cmd = new SqlCommand(deleteQuery, conn))
                {
                    cmd.Parameters.Add("@ProductID", SqlDbType.Int).Value = productId;

                    conn.Open();
                    int rowsAffected = cmd.ExecuteNonQuery();

                    if (rowsAffected == 0)
                    {
                        MessageBox.Show("No product found to delete!", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                }
                LoadProductData();
                MessageBox.Show("Product deleted successfully!", "Notification", MessageBoxButtons.OK, MessageBoxIcon.Information);
                
                ClearFields();
            }
            catch (SqlException ex) when (ex.Number == 547)
            {
                MessageBox.Show(
                    "Cannot delete this product because there is related data in the orders (ORDER_DETAILS)!",
                    "Cannot Delete",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error deleting product: " + ex.Message, "Notification", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void button14_Click_1(object sender, EventArgs e)
        {
            ClearFields();
            ProductDTV.ClearSelection();
            LoadProductData();
        }

        private void ProductDTV_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= ProductDTV.Rows.Count)
                return;

            DataGridViewRow row = ProductDTV.Rows[e.RowIndex];
            if (row.IsNewRow)
                return;

            txtProID.Text = GetCellString(row, "PRODUCTID");
            txtname.Text = GetCellString(row, "PRODUCTNAME");
            txtSelling.Text = GetCellString(row, "PRICE");
            txtCost.Text = GetCellString(row, "COSTPRICE");
            txtStock.Text = GetCellString(row, "STOCKQUANTITY");

            if (row.Cells["CATEGORYID"].Value != null &&
                row.Cells["CATEGORYID"].Value != DBNull.Value &&
                int.TryParse(row.Cells["CATEGORYID"].Value.ToString(), out int categoryId))
            {
                cboCategoryId.SelectedValue = categoryId;
            }

            if (row.Cells["SUPPLIERID"].Value != null &&
                row.Cells["SUPPLIERID"].Value != DBNull.Value &&
                int.TryParse(row.Cells["SUPPLIERID"].Value.ToString(), out int supplierId))
            {
                cboSuppID.SelectedValue = supplierId;
            }

            string statusVal = GetCellString(row, "STATUS");
            int.TryParse(txtStock.Text.Trim(), out int stockQty);
            string resolvedStatus = ResolveProductStatus(stockQty, statusVal);

            if (cboStatus != null)
            {
                cboStatus.Text = resolvedStatus;
            }

            if (row.Cells["DATEADDED"].Value != null &&
                row.Cells["DATEADDED"].Value != DBNull.Value &&
                DateTime.TryParse(row.Cells["DATEADDED"].Value.ToString(), out DateTime dateAdded))
            {
                if (dateAdded < dtDate.MinDate)
                    dtDate.Value = dtDate.MinDate;
                else if (dateAdded > dtDate.MaxDate)
                    dtDate.Value = dtDate.MaxDate;
                else
                    dtDate.Value = dateAdded;
            }

            selectedImagePath = GetCellString(row, "PRODUCTIMAGE");
            LoadProductImageToPictureBox(selectedImagePath);

        }
        private string GetCellString(DataGridViewRow row, string columnName)
        {
            if (row?.DataGridView == null || !row.DataGridView.Columns.Contains(columnName))
                return string.Empty;

            return row.Cells[columnName].Value?.ToString()?.Trim() ?? string.Empty;
        }

        

        private void txtStock_TextChanged(object sender, EventArgs e)
        {
            if (cboStatus == null) return;

            if (int.TryParse(txtStock.Text.Trim(), out int qty))
            {
                cboStatus.Text = ResolveProductStatus(qty, cboStatus.Text);
            }
        }

        private void txtSearch_TextChanged(object sender, EventArgs e)
        {
            try
            {
                string rawText = txtSearch.Text.Trim();

                if (string.IsNullOrWhiteSpace(rawText) || rawText == "Search...")
                {
                    LoadProductData();
                    return;
                }

                string query = @"
                    SELECT PRODUCTID,
                           PRODUCTNAME,
                           CATEGORYID,
                           SUPPLIERID,
                           PRICE,
                           COSTPRICE,
                           STOCKQUANTITY,
                           [STATUS],
                           DATEADDED,
                           PRODUCTIMAGE
                    FROM dbo.PRODUCT
                    WHERE CAST(PRODUCTID AS NVARCHAR(50)) LIKE @Keyword
                       OR PRODUCTNAME LIKE @Keyword
                       OR [STATUS] LIKE @Keyword
                    ORDER BY PRODUCTID;";

                using (SqlConnection conn = new SqlConnection(ConnString))
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@Keyword", SqlDbType.NVarChar, 150).Value = "%" + rawText + "%";

                    using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                    {
                        DataTable dt = new DataTable();
                        adapter.Fill(dt);

                        ProductDTV.DataSource = null;
                        ProductDTV.DataSource = dt;
                       
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error searching for products: " + ex.Message, "Notification", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnChoose_Click(object sender, EventArgs e)
        {
            try
            {
                using (OpenFileDialog ofd = new OpenFileDialog())
                {
                    ofd.Title = "Select Product Image";
                    ofd.Filter = "Image Files (*.jpg;*.jpeg;*.png;*.bmp;*.gif)|*.jpg;*.jpeg;*.png;*.bmp;*.gif";
                    ofd.Multiselect = false;

                    if (ofd.ShowDialog() != DialogResult.OK)
                        return;

                    // Tạo thư mục lưu ảnh nếu chưa có
                    if (!Directory.Exists(ProductImagesFolder))
                    {
                        Directory.CreateDirectory(ProductImagesFolder);
                    }

                    // Đặt tên file mới tránh trùng tên khi thêm nhiều sản phẩm
                    string ext = Path.GetExtension(ofd.FileName);
                    string baseName = Path.GetFileNameWithoutExtension(ofd.FileName);
                    string safeName = string.Concat(baseName.Where(c => !Path.GetInvalidFileNameChars().Contains(c)));
                    if (string.IsNullOrWhiteSpace(safeName))
                        safeName = "product";

                    string newFileName = $"{safeName}_{DateTime.Now:yyyyMMddHHmmssfff}{ext}";
                    string destinationPath = Path.Combine(ProductImagesFolder, newFileName);

                    File.Copy(ofd.FileName, destinationPath, overwrite: true);

                    // Lưu đường dẫn ảnh để Add / Update ghi vào cột PRODUCTIMAGE
                    selectedImagePath = destinationPath;

                    // Hiển thị xem trước lên picProduct
                    LoadProductImageToPictureBox(selectedImagePath);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error uploading image: " + ex.Message, "Notification", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void txtSearch_MaskInputRejected(object sender, MaskInputRejectedEventArgs e)
        {

        }
    }
}
