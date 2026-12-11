using System;
using System.Collections.Generic;
using System.ComponentModel;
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
    public partial class Form1 : Form
    {
    
        public static int LoggedInEmployeeId { get; set; } = 0;
        private DataTable pendingOrdersTable;
       
        private readonly string ConnString = @"Data Source=.;Initial Catalog=ToyStore;Integrated Security=True;";
        
        public Form1()
        {
            InitializeComponent();
            LockOrderIdControl(); 
            LoadNextOrderId();
            lblDate.Text = DateTime.Now.ToString("ddd,dd/MM/yyyy");
            lblDateInfor.Text = DateTime.Now.ToString("dd/MM/yyyy");
            MenuSet.ApplyMenuPermissions(this, lblRoleInfo: lblRole);
            MenuSet.BindMenuNavigation(this, this);
            InitCartTable();
            AddCartActionButtons();
            HookPendingOrderTripleClick();

            if (dgvCart != null)
            {
                dgvCart.CellDoubleClick -= dgvCart_CellDoubleClick;
                dgvCart.CellDoubleClick += dgvCart_CellDoubleClick;

                dgvCart.KeyDown -= dgvCart_KeyDown;
                dgvCart.KeyDown += dgvCart_KeyDown;
            }

            LoadProductsFromDatabase();
            SetEmployeeIdToForm();
           

            UpdateCartTotal();
            LoadPendingOrders();
         
           
            LoadPendingOrders();
            if (txtSearch != null)
            {
                txtSearch.TextChanged -= txtSearch_TextChanged;
                txtSearch.TextChanged += txtSearch_TextChanged;
            }

            if (dgvPendingOrders != null)
                dgvPendingOrders.Visible = true;
        }
        private int _pendingClickCount = 0;
        private int _lastPendingRowIndex = -1;
        private DateTime _lastPendingClickTime = DateTime.MinValue;
        public static string LoggedInUsername { get; set; } = "";
        private void HookPendingOrderTripleClick()
        {
            if (dgvPendingOrders == null) return;

            dgvPendingOrders.CellMouseDown -= dgvPendingOrders_CellMouseClick;
            dgvPendingOrders.CellMouseDown += dgvPendingOrders_CellMouseClick;
        }
        private void ApplyProductSearch(string rawKeyword)
        {
            string keyword = (rawKeyword ?? "").Trim();

            // Bỏ qua nếu đang để chữ gợi ý "Search..." hoặc xóa trống ô tìm kiếm
            if (string.IsNullOrWhiteSpace(keyword) ||
                keyword.Equals("Search...", StringComparison.OrdinalIgnoreCase) ||
                keyword.Equals("Search", StringComparison.OrdinalIgnoreCase))
            {
                currentPage = 1;
                LoadProductsFromDatabase();
                return;
            }

            string normalizedPriceText = keyword
                .Replace("đ", "")
                .Replace("Đ", "")
                .Replace(",", "")
                .Replace(".", "")
                .Trim();

            bool isIntId = int.TryParse(keyword, out int exactProductId);
            bool isPriceNumber = decimal.TryParse(normalizedPriceText, out decimal priceValue);

            string sql = @"
        SELECT PRODUCTID,
               PRODUCTNAME,
               PRICE,
               STOCKQUANTITY,
               [STATUS],
               PRODUCTIMAGE
        FROM dbo.PRODUCT
        WHERE ([STATUS] IS NULL OR UPPER(LTRIM(RTRIM([STATUS]))) <> N'INACTIVE')
          AND (
                PRODUCTNAME LIKE N'%' + @Keyword + N'%'
                OR (@IsId = 1 AND PRODUCTID = @ExactId)
                OR (@IsPrice = 1 AND PRICE = @PriceValue)
              )
        ORDER BY PRODUCTID;";

            using (SqlConnection conn = new SqlConnection(ConnString))
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            using (SqlDataAdapter da = new SqlDataAdapter(cmd))
            {
                cmd.Parameters.Add("@Keyword", SqlDbType.NVarChar, 150).Value = keyword;
                cmd.Parameters.Add("@IsId", SqlDbType.Int).Value = isIntId ? 1 : 0;
                cmd.Parameters.Add("@ExactId", SqlDbType.Int).Value = isIntId ? exactProductId : -1;
                cmd.Parameters.Add("@IsPrice", SqlDbType.Int).Value = isPriceNumber ? 1 : 0;
                cmd.Parameters.Add("@PriceValue", SqlDbType.Decimal).Value = isPriceNumber ? priceValue : -1m;

                catalogTable = new DataTable();
                da.Fill(catalogTable);
            }

            int count = catalogTable.Rows.Count;
            totalPages = count == 0 ? 1 : (int)Math.Ceiling(count / (double)PageSize);
            currentPage = 1;

            RenderCurrentPage();
        }

        private int ResolveEmployeeIdFromAccount()
        {
            if (LoggedInEmployeeId > 0)
                return LoggedInEmployeeId;

            if (!string.IsNullOrWhiteSpace(LoggedInUsername))
            {
                string user = LoggedInUsername.Trim();
                string[] byUserQueries =
                {
            "SELECT TOP 1 EMPLOYEEID FROM dbo.ACCOUNT WHERE USERNAME = @User AND EMPLOYEEID IS NOT NULL;",
            "SELECT TOP 1 EMPLOYEEID FROM dbo.ACCOUNTS WHERE USERNAME = @User AND EMPLOYEEID IS NOT NULL;",
            "SELECT TOP 1 EMPLOYEEID FROM dbo.ACCOUNT WHERE ACCOUNTNAME = @User AND EMPLOYEEID IS NOT NULL;",
            "SELECT TOP 1 EMPLOYEEID FROM dbo.ACCOUNTS WHERE ACCOUNTNAME = @User AND EMPLOYEEID IS NOT NULL;"
        };

                using (SqlConnection conn = new SqlConnection(ConnString))
                {
                    conn.Open();
                    foreach (string sql in byUserQueries)
                    {
                        try
                        {
                            using (SqlCommand cmd = new SqlCommand(sql, conn))
                            {
                                cmd.Parameters.Add("@User", SqlDbType.NVarChar, 100).Value = user;
                                object result = cmd.ExecuteScalar();
                                if (result != null && result != DBNull.Value && int.TryParse(result.ToString(), out int empId) && empId > 0)
                                {
                                    LoggedInEmployeeId = empId;
                                    return empId;
                                }
                            }
                        }
                        catch
                        {
                            // Thử câu tiếp theo nếu tên cột khác
                        }
                    }
                }
            }

            return 1;
        }

        private void SetEmployeeIdToForm()
        {
            int empId = ResolveEmployeeIdFromAccount();
            if (txtEmpId != null)
            {
                txtEmpId.Text = empId.ToString();
                txtEmpId.ReadOnly = true;
            }

        }        
        public class AddToCartEventArgs : EventArgs
        {
            public int ProductId { get; }
            public int Quantity { get; }

            public AddToCartEventArgs(int productId, int quantity)
            {
                ProductId = productId;
                Quantity = quantity;
            }
        }
        private void AddCartActionButtons()
        {
            if (dgvCart == null) return;

            if (!dgvCart.Columns.Contains("BtnMinus"))
            {
                DataGridViewButtonColumn btnMinus = new DataGridViewButtonColumn
                {
                    Name = "BtnMinus",
                    HeaderText = "",
                    Text = "-",
                    UseColumnTextForButtonValue = true,
                    Width = 35
                };
                dgvCart.Columns.Add(btnMinus);
            }

            if (!dgvCart.Columns.Contains("BtnPlus"))
            {
                DataGridViewButtonColumn btnPlus = new DataGridViewButtonColumn
                {
                    Name = "BtnPlus",
                    HeaderText = "",
                    Text = "+",
                    UseColumnTextForButtonValue = true,
                    Width = 35
                };
                dgvCart.Columns.Add(btnPlus);
            }

            dgvCart.CellContentClick -= dgvCart_CellContentClick;
            dgvCart.CellContentClick += dgvCart_CellContentClick;
        }

        private void dgvCart_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || cartTable == null || dgvCart == null) return;

            string colName = dgvCart.Columns[e.ColumnIndex].Name;
            if (colName != "BtnMinus" && colName != "BtnPlus") return;

            DataGridViewRow gridRow = dgvCart.Rows[e.RowIndex];
            int targetProductId = 0;

            if (gridRow.DataBoundItem is DataRowView drv && drv.Row.Table.Columns.Contains("ProductId"))
            {
                targetProductId = Convert.ToInt32(drv.Row["ProductId"]);
            }
            else if (dgvCart.Columns.Contains("ProductId") && gridRow.Cells["ProductId"]?.Value != null)
            {
                targetProductId = Convert.ToInt32(gridRow.Cells["ProductId"].Value);
            }

            if (targetProductId <= 0) return;

            DataRow targetRow = null;
            foreach (DataRow r in cartTable.Rows)
            {
                if (Convert.ToInt32(r["ProductId"]) == targetProductId)
                {
                    targetRow = r;
                    break;
                }
            }

            if (targetRow == null) return;

            int currentQty = Convert.ToInt32(targetRow["Quantity"]);
            decimal price = Convert.ToDecimal(targetRow["Price"]);

            if (colName == "BtnPlus")
            {
                int newQty = currentQty + 1;
                targetRow["Quantity"] = newQty;
                targetRow["Subtotal"] = newQty * price;
                UpdateCartTotal();
            }
            else if (colName == "BtnMinus")
            {
                if (currentQty > 1)
                {
                    int newQty = currentQty - 1;
                    targetRow["Quantity"] = newQty;
                    targetRow["Subtotal"] = newQty * price;
                    UpdateCartTotal();
                }
                else
                {
                    cartTable.Rows.Remove(targetRow);
                    UpdateCartTotal();
                }
            }
        }
    
        public partial class ProductCardControl : UserControl
        {
            private readonly PictureBox picProduct;
            private readonly Label lblName;
            private readonly Label lblPrice;
            private readonly Label lblStock;
            private readonly Button btnMinus;
            private readonly TextBox txtQty;
            private readonly Button btnPlus;
            private readonly Button btnAdd;

            public int ProductId { get; private set; }
            public new string ProductName { get; private set; }
            public decimal Price { get; private set; }
            public int StockQuantity { get; private set; }

            public event EventHandler<AddToCartEventArgs> AddToCartRequested;

            public ProductCardControl()
            {
                this.Size = new Size(240, 265);
                this.BackColor = Color.White;
                this.Margin = new Padding(10);
                this.Padding = new Padding(8);

                picProduct = new PictureBox
                {
                    SizeMode = PictureBoxSizeMode.Zoom,
                    BackColor = Color.White
                };

                lblName = new Label
                {
                    TextAlign = ContentAlignment.MiddleCenter,
                    Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                    ForeColor = Color.FromArgb(30, 41, 59),
                    AutoEllipsis = true
                };

                lblPrice = new Label
                {
                    TextAlign = ContentAlignment.MiddleCenter,
                    Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                    ForeColor = Color.FromArgb(245, 158, 11)
                };

                lblStock = new Label
                {
                    TextAlign = ContentAlignment.MiddleCenter,
                    Font = new Font("Segoe UI", 8.5f, FontStyle.Regular),
                    ForeColor = Color.FromArgb(71, 85, 105)
                };

                btnMinus = new Button
                {
                    Text = "-",
                    Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Color.FromArgb(241, 245, 249),
                    ForeColor = Color.FromArgb(30, 41, 59),
                    Cursor = Cursors.Hand
                };
                btnMinus.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);

                txtQty = new TextBox
                {
                    Text = "1",
                    TextAlign = HorizontalAlignment.Center,
                    BorderStyle = BorderStyle.FixedSingle,
                    Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                    ForeColor = Color.FromArgb(15, 23, 42)
                };

                btnPlus = new Button
                {
                    Text = "+",
                    Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Color.FromArgb(241, 245, 249),
                    ForeColor = Color.FromArgb(30, 41, 59),
                    Cursor = Cursors.Hand
                };
                btnPlus.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);

                btnAdd = new Button
                {
                    Text = "Add",
                    Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                    FlatStyle = FlatStyle.Flat,
                    ForeColor = Color.White,
                    BackColor = Color.FromArgb(16, 185, 129),
                    Cursor = Cursors.Hand
                };
                btnAdd.FlatAppearance.BorderSize = 0;

                btnMinus.Click += (s, e) =>
                {
                    int qty = GetInputQuantity();
                    if (qty > 1)
                        txtQty.Text = (qty - 1).ToString();
                    else
                        MessageBox.Show("Minimum quantity is 1.", "Notification", MessageBoxButtons.OK, MessageBoxIcon.Information);
                };

                btnPlus.Click += (s, e) =>
                {
                    int qty = GetInputQuantity();
                    if (qty + 1 > StockQuantity)
                    {
                        MessageBox.Show($"Product '{ProductName}' only has {StockQuantity} units in stock!",
                            "Exceeds Stock Limit", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    txtQty.Text = (qty + 1).ToString();
                };

                txtQty.KeyPress += (s, e) =>
                {
                    if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
                        e.Handled = true;
                };

                txtQty.Leave += (s, e) =>
                {
                    if (!int.TryParse(txtQty.Text.Trim(), out int qty) || qty < 1)
                    {
                        txtQty.Text = "1";
                        return;
                    }
                    if (qty > StockQuantity)
                    {
                        MessageBox.Show($"Quantity entered ({qty}) exceeds stock level ({StockQuantity}) for product '{ProductName}'!",
                            "Exceeds Stock Limit", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        txtQty.Text = StockQuantity > 0 ? StockQuantity.ToString() : "1";
                    }
                };

                btnAdd.Click += (s, e) =>
                {
                    if (!int.TryParse(txtQty.Text.Trim(), out int qty) || qty <= 0)
                    {
                        MessageBox.Show("Please enter a valid quantity (greater than 0).",
                            "Invalid Quantity", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        txtQty.Focus();
                        return;
                    }

                    if (qty > StockQuantity)
                    {
                        MessageBox.Show($"Cannot add {qty} units of product '{ProductName}'. Only {StockQuantity} units available!",
                            "Exceeds Stock Limit", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    AddToCartRequested?.Invoke(this, new AddToCartEventArgs(ProductId, qty));
                };

                this.Controls.Add(picProduct);
                this.Controls.Add(lblName);
                this.Controls.Add(lblPrice);
                this.Controls.Add(lblStock);
                this.Controls.Add(btnMinus);
                this.Controls.Add(txtQty);
                this.Controls.Add(btnPlus);
                this.Controls.Add(btnAdd);

                this.Paint += (s, e) =>
                {
                    using (Pen borderPen = new Pen(Color.FromArgb(203, 213, 225), 1))
                    {
                        e.Graphics.DrawRectangle(borderPen, 0, 0, this.Width - 1, this.Height - 1);
                    }
                };
            }

            private int GetInputQuantity()
            {
                return int.TryParse(txtQty.Text.Trim(), out int qty) && qty > 0 ? qty : 1;
            }

            public void SetData(int id, string name, decimal price, int stock, string imagePath)
            {
                ProductId = id;
                ProductName = name;
                Price = price;
                StockQuantity = stock;

                lblName.Text = name;
                lblPrice.Text = $"Giá: {price:N0} đ";
                lblStock.Text = $"Sẵn có: {stock}";
                txtQty.Text = "1";
                picProduct.Image = LoadSafeImage(imagePath);

                bool hasStock = stock > 0;
                btnMinus.Enabled = hasStock;
                btnPlus.Enabled = hasStock;
                txtQty.Enabled = hasStock;
                btnAdd.Enabled = hasStock;
                btnAdd.Text = hasStock ? "Add" : "Out";
            }

            public void LayoutCardContent()
            {
                int pad = 8;
                int innerWidth = Math.Max(130, this.Width - pad * 2);

                int addBtnHeight = 26;
                int qtyRowHeight = 24;
                int stockHeight = 16;
                int priceHeight = 19;
                int nameHeight = 22;
                int gap = 3;

                int reservedBottom = nameHeight + priceHeight + stockHeight + qtyRowHeight + addBtnHeight + gap * 4 + 8;
                int picHeight = Math.Max(65, this.Height - pad * 2 - reservedBottom);

                // Ảnh chiếm phần lớn khung trên giống mẫu
                picProduct.Location = new Point(pad, pad);
                picProduct.Size = new Size(innerWidth, picHeight);

                int y = picProduct.Bottom + 4;
                lblName.Location = new Point(pad, y);
                lblName.Size = new Size(innerWidth, nameHeight);

                y += nameHeight + gap;
                lblPrice.Location = new Point(pad, y);
                lblPrice.Size = new Size(innerWidth, priceHeight);

                y += priceHeight + gap;
                lblStock.Location = new Point(pad, y);
                lblStock.Size = new Size(innerWidth, stockHeight);

                // Cụm [-] [ô nhập số] [+] gọn gàng
                y += stockHeight + gap + 1;
                int minusWidth = 28;
                int plusWidth = 28;
                int qtyWidth = Math.Max(46, Math.Min(76, innerWidth - minusWidth - plusWidth - 12));
                int qtyTotalW = minusWidth + qtyWidth + plusWidth + 6;
                int qtyStartX = pad + (innerWidth - qtyTotalW) / 2;

                btnMinus.SetBounds(qtyStartX, y, minusWidth, qtyRowHeight);
                txtQty.SetBounds(qtyStartX + minusWidth + 3, y + 2, qtyWidth, qtyRowHeight - 3);
                btnPlus.SetBounds(qtyStartX + minusWidth + qtyWidth + 6, y, plusWidth, qtyRowHeight);

                // Nút Add vừa vặn phía dưới
                y += qtyRowHeight + gap + 2;
                int addWidth = Math.Max(90, Math.Min(150, innerWidth - 20));
                int addStartX = pad + (innerWidth - addWidth) / 2;
                btnAdd.SetBounds(addStartX, y, addWidth, addBtnHeight);
            }

            private Image LoadSafeImage(string imagePath)
            {
                if (string.IsNullOrWhiteSpace(imagePath))
                    return null;

                string fullPath = imagePath.Trim();
                string imagesDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ProductImages");

                if (!File.Exists(fullPath))
                {
                    string inImagesDir = Path.Combine(imagesDir, fullPath);
                    string inBaseDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, fullPath);

                    if (File.Exists(inImagesDir)) fullPath = inImagesDir;
                    else if (File.Exists(inBaseDir)) fullPath = inBaseDir;
                    else return null;
                }

                using (var fs = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var img = Image.FromStream(fs))
                {
                    return new Bitmap(img);
                }
            }

            public void DisposeImage()
            {
                if (picProduct.Image != null)
                {
                    picProduct.Image.Dispose();
                    picProduct.Image = null;
                }
            }
        }

        public new string ProductName { get; private set; }
        private const int PageSize = 2;
        private int currentPage = 1;
        private int totalPages = 1;
        private DataTable catalogTable = new DataTable();

        // Gọi hàm này trong Form_Load (hoặc khi mở form)
        private void LoadProductsFromDatabase()
        {
            string sql = @"
        SELECT PRODUCTID,
               PRODUCTNAME,
               PRICE,
               STOCKQUANTITY,
               [STATUS],
               PRODUCTIMAGE
        FROM dbo.PRODUCT
        WHERE ([STATUS] IS NULL OR UPPER(LTRIM(RTRIM([STATUS]))) <> N'INACTIVE')
        ORDER BY PRODUCTID;";

            using (SqlConnection conn = new SqlConnection(ConnString))
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            using (SqlDataAdapter da = new SqlDataAdapter(cmd))
            {
                catalogTable = new DataTable();
                da.Fill(catalogTable);
            }

            int count = catalogTable.Rows.Count;
            totalPages = count == 0 ? 1 : (int)Math.Ceiling(count / (double)PageSize);

            if (currentPage < 1) currentPage = 1;
            if (currentPage > totalPages) currentPage = totalPages;

            RenderCurrentPage();
        }
        private void LoadPendingOrders()
        {
            if (dgvPendingOrders == null)
                return;

            string sql = @"
        SELECT o.ORDERID,
               ISNULL(c.CUSTOMERNAME, N'Khách lẻ') AS CustomerName,
               ISNULL(c.PHONE, N'') AS Phone,
               ISNULL(c.ADDRESS, N'Chưa cập nhật') AS Address,
               o.TOTAL,
               o.[STATUS]
        FROM dbo.ORDERS o
        LEFT JOIN dbo.CUSTOMERS c ON o.CUSTOMERID = c.CUSTOMERID
       WHERE UPPER(LTRIM(RTRIM(ISNULL(o.[STATUS], N'')))) IN (N'PENDING', N'PROCESSING')
        ORDER BY o.ORDERID DESC;";

            using (SqlConnection conn = new SqlConnection(ConnString))
            using (SqlDataAdapter da = new SqlDataAdapter(sql, conn))
            {
                pendingOrdersTable = new DataTable();
                da.Fill(pendingOrdersTable);
            }

            dgvPendingOrders.AutoGenerateColumns = true;
            dgvPendingOrders.DataSource = pendingOrdersTable;
        }
        private void RenderCurrentPage()
        {
            if (flpCatalog == null)
                return;

            flpCatalog.AutoScroll = false;
            flpCatalog.WrapContents = false;

            foreach (Control ctrl in flpCatalog.Controls)
            {
                if (ctrl is ProductCardControl oldCard)
                {
                    oldCard.DisposeImage();
                }
                ctrl.Dispose();
            }
            flpCatalog.Controls.Clear();

            int startIdx = (currentPage - 1) * PageSize;
            int endIdx = Math.Min(startIdx + PageSize, catalogTable.Rows.Count);
            int visibleCount = endIdx - startIdx;

            int availableHeight = Math.Max(160, flpCatalog.ClientSize.Height - 24);
            int cardHeight = Math.Min(270, availableHeight);
            int cardWidth = Math.Max(180, Math.Min(260, (flpCatalog.ClientSize.Width - 60) / 2));

            int totalRowWidth = visibleCount * cardWidth + (visibleCount > 1 ? (visibleCount - 1) * 20 : 0);
            int leftMargin = Math.Max(12, (flpCatalog.ClientSize.Width - totalRowWidth) / 2);

            flpCatalog.SuspendLayout();
            for (int i = startIdx; i < endIdx; i++)
            {
                DataRow row = catalogTable.Rows[i];

                var card = new ProductCardControl();
                card.Size = new Size(cardWidth, cardHeight);
                card.Margin = new Padding(i == startIdx ? leftMargin : 10, 12, 10, 12);
                card.LayoutCardContent();

                card.SetData(
                    id: Convert.ToInt32(row["PRODUCTID"]),
                    name: row["PRODUCTNAME"]?.ToString() ?? "",
                    price: Convert.ToDecimal(row["PRICE"]),
                    stock: Convert.ToInt32(row["STOCKQUANTITY"]),
                    imagePath: row["PRODUCTIMAGE"]?.ToString() ?? ""
                );

                card.AddToCartRequested -= ProductCard_AddToCartRequested;
                card.AddToCartRequested += ProductCard_AddToCartRequested;
                flpCatalog.Controls.Add(card);
            }
            flpCatalog.ResumeLayout();

            if (lblnumber != null)
                lblnumber.Text = $"{currentPage}/{totalPages}";

            if (btnTruoc != null)
                btnTruoc.Enabled = currentPage > 1;

            if (btnSau != null)
                btnSau.Enabled = currentPage < totalPages;
        }

        private DataTable cartTable;
        private void ProductCard_AddToCartRequested(object sender, AddToCartEventArgs e)
        {
            if (cartTable == null)
                InitCartTable();

            DataRow[] foundRows = catalogTable.Select($"PRODUCTID = {e.ProductId}");
            if (foundRows.Length == 0)
                return;

            DataRow prodRow = foundRows[0];
            string productName = prodRow["PRODUCTNAME"]?.ToString() ?? "";
            decimal price = Convert.ToDecimal(prodRow["PRICE"]);
            int stockQty = Convert.ToInt32(prodRow["STOCKQUANTITY"]);

            DataRow existingRow = null;
            foreach (DataRow row in cartTable.Rows)
            {
                if (Convert.ToInt32(row["ProductId"]) == e.ProductId)
                {
                    existingRow = row;
                    break;
                }
            }

            int currentInCart = existingRow != null ? Convert.ToInt32(existingRow["Quantity"]) : 0;
            int totalAfterAdd = currentInCart + e.Quantity;

            if (totalAfterAdd > stockQty)
            {
                MessageBox.Show(
                    $"In the cart there are {currentInCart} '{productName}', adding {e.Quantity} will result in {totalAfterAdd}, which exceeds the stock level ({stockQty})!",
                    "Exceeds Stock Limit",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            int targetRowIndex;
            if (existingRow != null)
            {
                existingRow["Quantity"] = totalAfterAdd;
                existingRow["Subtotal"] = totalAfterAdd * price;
                targetRowIndex = cartTable.Rows.IndexOf(existingRow);
            }
            else
            {
                DataRow newRow = cartTable.NewRow();
                newRow["ProductId"] = e.ProductId;
                newRow["ProductName"] = productName;
                newRow["Price"] = price;
                newRow["Quantity"] = e.Quantity;
                newRow["Subtotal"] = e.Quantity * price;
                cartTable.Rows.Add(newRow);
                targetRowIndex = cartTable.Rows.Count - 1;
            }

            if (dgvCart != null && targetRowIndex >= 0 && targetRowIndex < dgvCart.Rows.Count)
            {
                dgvCart.ClearSelection();
                dgvCart.Rows[targetRowIndex].Selected = true;

                foreach (DataGridViewCell cell in dgvCart.Rows[targetRowIndex].Cells)
                {
                    if (cell.Visible)
                    {
                        dgvCart.CurrentCell = cell;
                        break;
                    }
                }

                dgvCart.FirstDisplayedScrollingRowIndex = Math.Max(0, targetRowIndex);
            }

            UpdateCartTotal();
        }
        private void InitCartTable()
        {
            cartTable = new DataTable();
            cartTable.Columns.Add("ProductId", typeof(int));
            cartTable.Columns.Add("ProductName", typeof(string));
            cartTable.Columns.Add("Price", typeof(decimal));
            cartTable.Columns.Add("Quantity", typeof(int));
            cartTable.Columns.Add("Subtotal", typeof(decimal));

            if (dgvCart != null)
            {
                dgvCart.AutoGenerateColumns = true;
                dgvCart.DataSource = cartTable;
            }
        }
        private int SaveCustomerForCancel(SqlConnection conn, SqlTransaction tran, string rawName, string rawPhone, string rawAddress)
        {
            string finalName = string.IsNullOrWhiteSpace(rawName) ? "Khách lẻ" : rawName.Trim();
            string finalPhone = string.IsNullOrWhiteSpace(rawPhone) ? "0000000000" : rawPhone.Trim();
            string finalAddress = string.IsNullOrWhiteSpace(rawAddress) ? "Chưa cập nhật" : rawAddress.Trim();

            string insertCustomerSql = @"
        INSERT INTO dbo.CUSTOMERS (CUSTOMERNAME, PHONE, EMAIL, ADDRESS)
        VALUES (@CustomerName, @Phone, @Email, @Address);
        SELECT CAST(SCOPE_IDENTITY() AS INT);";

            using (SqlCommand cmdCust = new SqlCommand(insertCustomerSql, conn, tran))
            {
                cmdCust.Parameters.Add("@CustomerName", SqlDbType.NVarChar, 150).Value = finalName;
                cmdCust.Parameters.Add("@Phone", SqlDbType.VarChar, 30).Value = finalPhone;
                cmdCust.Parameters.Add("@Email", SqlDbType.NVarChar, 150).Value = "guest@gmail.com";
                cmdCust.Parameters.Add("@Address", SqlDbType.NVarChar, 250).Value = finalAddress;
                return Convert.ToInt32(cmdCust.ExecuteScalar());
            }
        }

        private void CancelPendingOrder(int orderId)
        {
            DialogResult confirm = MessageBox.Show(
                $"Confirm canceling order #{orderId} (save status as Cancelled and restock inventory)?",
                "Confirm Order Cancellation",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (confirm != DialogResult.Yes) return;

            int employeeId = ResolveEmployeeIdFromAccount();
            string inputName = txtname?.Text ?? "";
            string inputPhone = txtPhone?.Text ?? "";
            string inputAddress = txtAddress?.Text ?? "";

            using (SqlConnection conn = new SqlConnection(ConnString))
            {
                conn.Open();
                SqlTransaction tran = conn.BeginTransaction();

                try
                {
                    object custObj;
                    string getCustSql = "SELECT CUSTOMERID FROM dbo.ORDERS WHERE ORDERID = @OrderId;";
                    using (SqlCommand cmdGetCust = new SqlCommand(getCustSql, conn, tran))
                    {
                        cmdGetCust.Parameters.Add("@OrderId", SqlDbType.Int).Value = orderId;
                        custObj = cmdGetCust.ExecuteScalar();
                    }

                    if (custObj == null)
                    {
                        tran.Rollback();
                        MessageBox.Show($"Order #{orderId} not found.", "Notification", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    int customerId;
                    if (custObj == DBNull.Value || Convert.ToInt32(custObj) <= 0 ||
                        !string.IsNullOrWhiteSpace(inputName) || !string.IsNullOrWhiteSpace(inputPhone) || !string.IsNullOrWhiteSpace(inputAddress))
                    {
                        customerId = SaveCustomerForCancel(conn, tran, inputName, inputPhone, inputAddress);
                    }
                    else
                    {
                        customerId = Convert.ToInt32(custObj);
                    }

                  
                    string restoreStockSql = @"
                UPDATE p
                SET p.STOCKQUANTITY = p.STOCKQUANTITY + od.QUANTITY
                FROM dbo.PRODUCT p
                INNER JOIN dbo.ORDER_DETAILS od ON p.PRODUCTID = od.PRODUCTID
                WHERE od.ORDERID = @OrderId;";

                    using (SqlCommand cmdRestore = new SqlCommand(restoreStockSql, conn, tran))
                    {
                        cmdRestore.Parameters.Add("@OrderId", SqlDbType.Int).Value = orderId;
                        cmdRestore.ExecuteNonQuery();
                    }

                    // Lưu CUSTOMERID + cập nhật trạng thái Cancelled
                    string cancelOrderSql = @"
                UPDATE dbo.ORDERS
                SET CUSTOMERID = @CustomerId,
                    EMPLOYEEID = @EmployeeId,
                    [STATUS] = N'Cancelled'
                WHERE ORDERID = @OrderId;";

                    using (SqlCommand cmdCancel = new SqlCommand(cancelOrderSql, conn, tran))
                    {
                        cmdCancel.Parameters.Add("@CustomerId", SqlDbType.Int).Value = customerId;
                        cmdCancel.Parameters.Add("@EmployeeId", SqlDbType.Int).Value = employeeId;
                        cmdCancel.Parameters.Add("@OrderId", SqlDbType.Int).Value = orderId;
                        cmdCancel.ExecuteNonQuery();
                    }

                    tran.Commit();

                    if (txtOrID?.Text.Trim() == orderId.ToString())
                    {
                        ResetCartAndForm(keepOrderId: false);
                    }

                    LoadPendingOrders();
                    LoadProductsFromDatabase();

                    MessageBox.Show($"Order #{orderId} (Cancelled) has been canceled, customer saved (ID: {customerId}) and inventory restocked.",
                        "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    tran.Rollback();
                    MessageBox.Show("Error canceling order: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }


        private void label1_Click(object sender, EventArgs e)
        {

        }

        private void label2_Click(object sender, EventArgs e)
        {

        }

        private void button6_Click(object sender, EventArgs e)
        {

        }

        private void label10_Click(object sender, EventArgs e)
        {

        }

        private void button7_Click(object sender, EventArgs e)
        {

        }

        private void button3_Click(object sender, EventArgs e)
        {

        }

        private void panel2_Paint(object sender, PaintEventArgs e)
        {

        }

        private void button9_Click(object sender, EventArgs e)
        {

        }

        private void Form1_Load(object sender, EventArgs e)
        {

        }

        private void dataGridView3_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }

        private void btnTruoc_Click(object sender, EventArgs e)
        {
            if (currentPage > 1)
            {
                currentPage--;
                RenderCurrentPage();
            }
        }

        private void btnSau_Click(object sender, EventArgs e)
        {
            if (currentPage < totalPages)
            {
                currentPage++;
                RenderCurrentPage();
            }
        }
        private decimal currentCartTotal = 0;

        private void UpdateCartTotal()
        {
            decimal total = 0;

            if (cartTable != null)
            {
                foreach (DataRow row in cartTable.Rows)
                {
                    if (row["Subtotal"] != DBNull.Value)
                    {
                        total += Convert.ToDecimal(row["Subtotal"]);
                    }
                }
            }

            currentCartTotal = total;

            // Đổi lblTotal thành tên Label tổng tiền trên form của cậu
            if (lblTotal != null)
            {
                lblTotal.Text = $"{total:N0} đ";
            }

            UpdateChangeAmount();
        }

       

        private void UpdateChangeAmount()
        {
            if (txtChange == null)
                return;

            string raw = txtCustomer?.Text.Replace(",", "").Replace(".", "").Replace("đ", "").Trim();
            if (string.IsNullOrWhiteSpace(raw) || !decimal.TryParse(raw, out decimal cash))
            {
                txtChange.Text = "0 đ";
                return;
            }

            decimal change = cash - currentCartTotal;
            txtChange.Text = change >= 0 ? $"{change:N0} đ" : $"Thiếu {Math.Abs(change):N0} đ";
        }

        private void txtCustomer_TextChanged(object sender, EventArgs e)
        {
            UpdateChangeAmount();
        }

        private void button11_Click(object sender, EventArgs e)
        {
            if (cartTable == null || cartTable.Rows.Count == 0)
            {
                MessageBox.Show("The shopping cart is empty, please add products before checkout.",
                    "Notification", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string rawCash = txtCustomer?.Text.Replace(",", "").Replace(".", "").Replace("đ", "").Trim();
            if (!decimal.TryParse(rawCash, out decimal customerCash) || customerCash <= 0)
            {
                MessageBox.Show("Please enter a valid amount of money given by the customer (greater than 0).",
                    "Invalid Payment", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtCustomer?.Focus();
                return;
            }

            if (customerCash < currentCartTotal)
            {
                MessageBox.Show(
                    $"Customer gave {customerCash:N0} đ, still short {currentCartTotal - customerCash:N0} đ compared to total {currentCartTotal:N0} đ.",
                    "Insufficient Payment", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtCustomer?.Focus();
                return;
            }

            string customerName = txtname?.Text.Trim() ?? "";
            string customerPhone = txtPhone?.Text.Trim() ?? "";
            string customerAddress = txtAddress?.Text.Trim() ?? "";

            if (!string.IsNullOrEmpty(customerPhone))
            {
                string digitsOnly = new string(customerPhone.Where(char.IsDigit).ToArray());
                if (digitsOnly.Length < 8 || digitsOnly.Length > 15)
                {
                    MessageBox.Show("Invalid phone number (must be between 8 and 15 digits).",
                        "Customer Information", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtPhone?.Focus();
                    return;
                }
                customerPhone = digitsOnly;
            }

            string finalName = string.IsNullOrWhiteSpace(customerName) ? "Khách lẻ" : customerName;
            string finalPhone = string.IsNullOrWhiteSpace(customerPhone) ? "0000000000" : customerPhone;
            string finalAddress = string.IsNullOrWhiteSpace(customerAddress) ? "Chưa cập nhật" : customerAddress;
            string orderStatus = "Completed";
            int resolvedEmployeeId = ResolveEmployeeIdFromAccount();

            // Đọc mã hóa đơn chờ trước khi reset form
            bool isPendingOrder = int.TryParse(txtOrID?.Text.Trim(), out int pendingOrderId) && pendingOrderId > 0;

            using (SqlConnection conn = new SqlConnection(ConnString))
            {
                conn.Open();
                SqlTransaction tran = conn.BeginTransaction();

                try
                {
                    int finalOrderId;
                    int customerIdForMsg = 0;

                    if (isPendingOrder)
                    {
                        int? existingCustomerId = null;
                        string checkPendingSql = @"
                    SELECT CUSTOMERID
                    FROM dbo.ORDERS
                    WHERE ORDERID = @OrderId
                      AND UPPER(LTRIM(RTRIM(ISNULL([STATUS], N'')))) IN (N'PENDING', N'PROCESSING');";

                        using (SqlCommand cmdCheck = new SqlCommand(checkPendingSql, conn, tran))
                        {
                            cmdCheck.Parameters.Add("@OrderId", SqlDbType.Int).Value = pendingOrderId;
                            object custObj = cmdCheck.ExecuteScalar();
                            if (custObj != null && custObj != DBNull.Value)
                                existingCustomerId = Convert.ToInt32(custObj);
                        }

                        if (existingCustomerId.HasValue)
                        {
                            customerIdForMsg = existingCustomerId.Value;

                            // 1. Cập nhật thông tin khách hàng
                            string updateCustSql = @"
                        UPDATE dbo.CUSTOMERS
                        SET CUSTOMERNAME = @CustomerName,
                            PHONE = @Phone,
                            ADDRESS = @Address
                        WHERE CUSTOMERID = @CustomerId;";

                            using (SqlCommand cmdCust = new SqlCommand(updateCustSql, conn, tran))
                            {
                                cmdCust.Parameters.Add("@CustomerName", SqlDbType.NVarChar, 150).Value = finalName;
                                cmdCust.Parameters.Add("@Phone", SqlDbType.VarChar, 30).Value = finalPhone;
                                cmdCust.Parameters.Add("@Address", SqlDbType.NVarChar, 250).Value = finalAddress;
                                cmdCust.Parameters.Add("@CustomerId", SqlDbType.Int).Value = existingCustomerId.Value;
                                cmdCust.ExecuteNonQuery();
                            }

                            // 2. Hoàn kho cũ -> xóa ORDER_DETAILS cũ -> ghi ORDER_DETAILS mới + trừ kho mới
                            string restoreStockSql = @"
                        UPDATE p
                        SET p.STOCKQUANTITY = p.STOCKQUANTITY + od.QUANTITY
                        FROM dbo.PRODUCT p
                        INNER JOIN dbo.ORDER_DETAILS od ON p.PRODUCTID = od.PRODUCTID
                        WHERE od.ORDERID = @OrderId;";

                            using (SqlCommand cmdRestore = new SqlCommand(restoreStockSql, conn, tran))
                            {
                                cmdRestore.Parameters.Add("@OrderId", SqlDbType.Int).Value = pendingOrderId;
                                cmdRestore.ExecuteNonQuery();
                            }

                            string deleteDetailSql = "DELETE FROM dbo.ORDER_DETAILS WHERE ORDERID = @OrderId;";
                            using (SqlCommand cmdDel = new SqlCommand(deleteDetailSql, conn, tran))
                            {
                                cmdDel.Parameters.Add("@OrderId", SqlDbType.Int).Value = pendingOrderId;
                                cmdDel.ExecuteNonQuery();
                            }

                            string insertDetailSql = @"
                        INSERT INTO dbo.ORDER_DETAILS (ORDERID, PRODUCTID, QUANTITY)
                        VALUES (@OrderId, @ProductId, @Quantity);";

                            string updateStockSql = @"
                        UPDATE dbo.PRODUCT
                        SET STOCKQUANTITY = STOCKQUANTITY - @Quantity
                        WHERE PRODUCTID = @ProductId AND STOCKQUANTITY >= @Quantity;";

                            foreach (DataRow row in cartTable.Rows)
                            {
                                int productId = Convert.ToInt32(row["ProductId"]);
                                int qty = Convert.ToInt32(row["Quantity"]);

                                using (SqlCommand cmdStock = new SqlCommand(updateStockSql, conn, tran))
                                {
                                    cmdStock.Parameters.Add("@ProductId", SqlDbType.Int).Value = productId;
                                    cmdStock.Parameters.Add("@Quantity", SqlDbType.Int).Value = qty;
                                    if (cmdStock.ExecuteNonQuery() == 0)
                                        throw new Exception($"Sản phẩm ID {productId} không đủ tồn kho khi chốt đơn.");
                                }

                                using (SqlCommand cmdDetail = new SqlCommand(insertDetailSql, conn, tran))
                                {
                                    cmdDetail.Parameters.Add("@OrderId", SqlDbType.Int).Value = pendingOrderId;
                                    cmdDetail.Parameters.Add("@ProductId", SqlDbType.Int).Value = productId;
                                    cmdDetail.Parameters.Add("@Quantity", SqlDbType.Int).Value = qty;
                                    cmdDetail.ExecuteNonQuery();
                                }
                            }

                            // 3. Chuyển trạng thái hóa đơn chờ sang Completed
                            string completeOrderSql = @"
                        UPDATE dbo.ORDERS
                        SET EMPLOYEEID = @EmployeeId,
                            TOTAL = @Total,
                            [STATUS] = N'Completed'
                        WHERE ORDERID = @OrderId;";

                            using (SqlCommand cmdComplete = new SqlCommand(completeOrderSql, conn, tran))
                            {
                                cmdComplete.Parameters.Add("@EmployeeId", SqlDbType.Int).Value = resolvedEmployeeId;
                                cmdComplete.Parameters.Add("@Total", SqlDbType.Decimal).Value = currentCartTotal;
                                cmdComplete.Parameters.Add("@OrderId", SqlDbType.Int).Value = pendingOrderId;

                                if (cmdComplete.ExecuteNonQuery() == 0)
                                    throw new Exception($"Could not update status to Completed for order #{pendingOrderId}.");
                            }

                            finalOrderId = pendingOrderId;
                        }
                        else
                        {
                            finalOrderId = InsertNewCompletedOrder(conn, tran, finalName, finalPhone, finalAddress, resolvedEmployeeId, orderStatus, out customerIdForMsg);
                        }
                    }
                    else
                    {
                        finalOrderId = InsertNewCompletedOrder(conn, tran, finalName, finalPhone, finalAddress, resolvedEmployeeId, orderStatus, out customerIdForMsg);
                    }

                    tran.Commit();

                    decimal diff = customerCash - currentCartTotal;
                    string statusNote = diff >= 0
                        ? $"Tiền thừa: {diff:N0} đ"
                        : $"Còn thiếu: {Math.Abs(diff):N0} đ";

                    MessageBox.Show(
                        $"Order #{finalOrderId} saved | Customer: {finalName} (ID: {customerIdForMsg}) | Address: {finalAddress} | Status: {orderStatus}" +
                        $"\nTotal: {currentCartTotal:N0} đ\n{statusNote}",
                        "Completion",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);

                    ResetCartAndForm(keepOrderId: false);
                    LoadPendingOrders();
                    LoadProductsFromDatabase();
                    LoadNextOrderId();
                }
                catch (Exception ex)
                {
                    tran.Rollback();
                    MessageBox.Show("Error during checkout: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
        private int InsertNewCompletedOrder(
     SqlConnection conn,
     SqlTransaction tran,
     string finalName,
     string finalPhone,
     string finalAddress,
     int resolvedEmployeeId,
     string orderStatus,
     out int customerId)
        {
            string insertCustomerSql = @"
        INSERT INTO dbo.CUSTOMERS (CUSTOMERNAME, PHONE, EMAIL, ADDRESS)
        VALUES (@CustomerName, @Phone, @Email, @Address);
        SELECT CAST(SCOPE_IDENTITY() AS INT);";

            using (SqlCommand cmdCust = new SqlCommand(insertCustomerSql, conn, tran))
            {
                cmdCust.Parameters.Add("@CustomerName", SqlDbType.NVarChar, 150).Value = finalName;
                cmdCust.Parameters.Add("@Phone", SqlDbType.VarChar, 30).Value = finalPhone;
                cmdCust.Parameters.Add("@Email", SqlDbType.NVarChar, 150).Value = "guest@gmail.com";
                cmdCust.Parameters.Add("@Address", SqlDbType.NVarChar, 250).Value = finalAddress;
                customerId = Convert.ToInt32(cmdCust.ExecuteScalar());
            }

            string insertOrderSql = @"
        INSERT INTO dbo.ORDERS (CUSTOMERID, EMPLOYEEID, TOTAL, [STATUS])
        VALUES (@CustomerId, @EmployeeId, @Total, @Status);
        SELECT CAST(SCOPE_IDENTITY() AS INT);";

            int newOrderId;
            using (SqlCommand cmdOrder = new SqlCommand(insertOrderSql, conn, tran))
            {
                cmdOrder.Parameters.Add("@CustomerId", SqlDbType.Int).Value = customerId;
                cmdOrder.Parameters.Add("@EmployeeId", SqlDbType.Int).Value = resolvedEmployeeId;
                cmdOrder.Parameters.Add("@Total", SqlDbType.Decimal).Value = currentCartTotal;
                cmdOrder.Parameters.Add("@Status", SqlDbType.NVarChar, 50).Value = orderStatus;
                newOrderId = Convert.ToInt32(cmdOrder.ExecuteScalar());
            }

            string insertDetailSql = @"
        INSERT INTO dbo.ORDER_DETAILS (ORDERID, PRODUCTID, QUANTITY)
        VALUES (@OrderId, @ProductId, @Quantity);";

            string updateStockSql = @"
        UPDATE dbo.PRODUCT
        SET STOCKQUANTITY = STOCKQUANTITY - @Quantity
        WHERE PRODUCTID = @ProductId AND STOCKQUANTITY >= @Quantity;";

            foreach (DataRow row in cartTable.Rows)
            {
                int productId = Convert.ToInt32(row["ProductId"]);
                int qty = Convert.ToInt32(row["Quantity"]);

                using (SqlCommand cmdStock = new SqlCommand(updateStockSql, conn, tran))
                {
                    cmdStock.Parameters.Add("@ProductId", SqlDbType.Int).Value = productId;
                    cmdStock.Parameters.Add("@Quantity", SqlDbType.Int).Value = qty;
                    if (cmdStock.ExecuteNonQuery() == 0)
                        throw new Exception($"Sản phẩm ID {productId} không đủ tồn kho khi chốt đơn.");
                }

                using (SqlCommand cmdDetail = new SqlCommand(insertDetailSql, conn, tran))
                {
                    cmdDetail.Parameters.Add("@OrderId", SqlDbType.Int).Value = newOrderId;
                    cmdDetail.Parameters.Add("@ProductId", SqlDbType.Int).Value = productId;
                    cmdDetail.Parameters.Add("@Quantity", SqlDbType.Int).Value = qty;
                    cmdDetail.ExecuteNonQuery();
                }
            }

            return newOrderId;
        }

        private void dgvCart_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            
        }

        private void flpCatalog_Paint(object sender, PaintEventArgs e)
        {

        }

        private void dgvCart_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || cartTable == null || e.RowIndex >= cartTable.Rows.Count)
                return;

            DataRow row = cartTable.Rows[e.RowIndex];
            string productName = row["ProductName"]?.ToString() ?? "sản phẩm này";
            int qty = Convert.ToInt32(row["Quantity"]);

            DialogResult confirm = MessageBox.Show(
                $"Are you sure you want to remove '{productName}' (Qty: {qty}) from the shopping cart?",
                "Confirm Removal",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (confirm == DialogResult.Yes)
            {
                cartTable.Rows.RemoveAt(e.RowIndex);
                UpdateCartTotal();
            }
        }

        private void dgvCart_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Delete)
            {
                e.Handled = true;
                SubtractOneFromCart();
            }
        }
        private void SubtractOneFromCart()
        {
            if (dgvCart == null || dgvCart.CurrentRow == null || dgvCart.CurrentRow.IsNewRow || cartTable == null)
                return;

            int targetProductId = 0;
            if (dgvCart.CurrentRow.DataBoundItem is DataRowView drv && drv.Row.Table.Columns.Contains("ProductId"))
            {
                targetProductId = Convert.ToInt32(drv.Row["ProductId"]);
            }
            else if (dgvCart.Columns.Contains("ProductId") && dgvCart.CurrentRow.Cells["ProductId"]?.Value != null)
            {
                targetProductId = Convert.ToInt32(dgvCart.CurrentRow.Cells["ProductId"].Value);
            }

            if (targetProductId <= 0)
                return;

            DataRow targetRow = null;
            foreach (DataRow r in cartTable.Rows)
            {
                if (Convert.ToInt32(r["ProductId"]) == targetProductId)
                {
                    targetRow = r;
                    break;
                }
            }

            if (targetRow == null)
                return;

            int currentQty = Convert.ToInt32(targetRow["Quantity"]);
            decimal price = Convert.ToDecimal(targetRow["Price"]);

            if (currentQty > 1)
            {
                int newQty = currentQty - 1;
                targetRow["Quantity"] = newQty;
                targetRow["Subtotal"] = newQty * price;
            }
            else
            {
                cartTable.Rows.Remove(targetRow);
            }

            UpdateCartTotal();
        }
        private void ResetCartAndForm(bool keepOrderId = false)
        {
            if (cartTable != null)
                cartTable.Clear();

            if (!keepOrderId && txtOrID != null)
                txtOrID.Clear();

            if (txtname != null) txtname.Clear();
            if (txtPhone != null) txtPhone.Clear();
            if (txtAddress != null) txtAddress.Clear();
            if (txtCustomer != null) txtCustomer.Clear();
            if (txtChange != null) txtChange.Text = "0 đ";

            UpdateCartTotal();
        }
       private void button14_Click(object sender, EventArgs e)
        {
            if (cartTable == null || cartTable.Rows.Count == 0)
            {
                MessageBox.Show("The shopping cart is empty, cannot save pending invoice.",
                    "Notification", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string customerName = txtname?.Text.Trim() ?? "";
            string customerPhone = txtPhone?.Text.Trim() ?? "";
            string customerAddress = txtAddress?.Text.Trim() ?? "";
            int resolvedEmployeeId = ResolveEmployeeIdFromAccount();

            using (SqlConnection conn = new SqlConnection(ConnString))
            {
                conn.Open();
                SqlTransaction tran = conn.BeginTransaction();

                try
                {
                    string finalName = string.IsNullOrWhiteSpace(customerName) ? "Khách lẻ" : customerName;
                    string finalPhone = string.IsNullOrWhiteSpace(customerPhone) ? "0000000000" : customerPhone;
                    string finalAddress = string.IsNullOrWhiteSpace(customerAddress) ? "Chưa cập nhật" : customerAddress;

                    string insertCustomerSql = @"
                INSERT INTO dbo.CUSTOMERS (CUSTOMERNAME, PHONE, EMAIL, ADDRESS)
                VALUES (@CustomerName, @Phone, @Email, @Address);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

                    int customerId;
                    using (SqlCommand cmdCust = new SqlCommand(insertCustomerSql, conn, tran))
                    {
                        cmdCust.Parameters.Add("@CustomerName", SqlDbType.NVarChar, 150).Value = finalName;
                        cmdCust.Parameters.Add("@Phone", SqlDbType.VarChar, 30).Value = finalPhone;
                        cmdCust.Parameters.Add("@Email", SqlDbType.NVarChar, 150).Value = "guest@toystore.local";
                        cmdCust.Parameters.Add("@Address", SqlDbType.NVarChar, 250).Value = finalAddress;
                        customerId = Convert.ToInt32(cmdCust.ExecuteScalar());
                    }

                    string insertOrderSql = @"
                INSERT INTO dbo.ORDERS (CUSTOMERID, EMPLOYEEID, TOTAL, [STATUS])
                VALUES (@CustomerId, @EmployeeId, @Total, N'Pending');
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

                    int pendingOrderId;
                    using (SqlCommand cmdOrder = new SqlCommand(insertOrderSql, conn, tran))
                    {
                        cmdOrder.Parameters.Add("@CustomerId", SqlDbType.Int).Value = customerId;
                        cmdOrder.Parameters.Add("@EmployeeId", SqlDbType.Int).Value = resolvedEmployeeId;
                        cmdOrder.Parameters.Add("@Total", SqlDbType.Decimal).Value = currentCartTotal;
                        pendingOrderId = Convert.ToInt32(cmdOrder.ExecuteScalar());
                    }

                    string insertDetailSql = @"
                INSERT INTO dbo.ORDER_DETAILS (ORDERID, PRODUCTID, QUANTITY)
                VALUES (@OrderId, @ProductId, @Quantity);";

                    string updateStockSql = @"
                UPDATE dbo.PRODUCT
                SET STOCKQUANTITY = STOCKQUANTITY - @Quantity
                WHERE PRODUCTID = @ProductId AND STOCKQUANTITY >= @Quantity;";

                    foreach (DataRow row in cartTable.Rows)
                    {
                        int productId = Convert.ToInt32(row["ProductId"]);
                        int qty = Convert.ToInt32(row["Quantity"]);

                        using (SqlCommand cmdStock = new SqlCommand(updateStockSql, conn, tran))
                        {
                            cmdStock.Parameters.Add("@ProductId", SqlDbType.Int).Value = productId;
                            cmdStock.Parameters.Add("@Quantity", SqlDbType.Int).Value = qty;
                            if (cmdStock.ExecuteNonQuery() == 0)
                                throw new Exception($"Sản phẩm ID {productId} không đủ tồn kho.");
                        }

                        using (SqlCommand cmdDetail = new SqlCommand(insertDetailSql, conn, tran))
                        {
                            cmdDetail.Parameters.Add("@OrderId", SqlDbType.Int).Value = pendingOrderId;
                            cmdDetail.Parameters.Add("@ProductId", SqlDbType.Int).Value = productId;
                            cmdDetail.Parameters.Add("@Quantity", SqlDbType.Int).Value = qty;
                            cmdDetail.ExecuteNonQuery();
                        }
                    }

                    tran.Commit();

                    MessageBox.Show($"Order #{pendingOrderId} has been added to the pending orders list.",
                        "Pending Order", MessageBoxButtons.OK, MessageBoxIcon.Information);

                    ResetCartAndForm(keepOrderId: false);
                    LoadPendingOrders();
                    LoadProductsFromDatabase();
                }
                catch (Exception ex)
                {
                    tran.Rollback();
                    MessageBox.Show("Error saving pending invoice: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void dgvPendingOrders_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            
          
        }

        private void dgvPendingOrders_CellMouseClick(object sender, DataGridViewCellMouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || e.RowIndex < 0 || dgvPendingOrders == null || e.RowIndex >= dgvPendingOrders.Rows.Count)
                return;

            DateTime now = DateTime.Now;
            double elapsedMs = (now - _lastPendingClickTime).TotalMilliseconds;

            if (e.RowIndex == _lastPendingRowIndex && elapsedMs <= 900)
            {
                _pendingClickCount++;
            }
            else
            {
                _pendingClickCount = 1;
                _lastPendingRowIndex = e.RowIndex;
            }

            _lastPendingClickTime = now;

            if (_pendingClickCount >= 3)
            {
                _pendingClickCount = 0;
                _lastPendingRowIndex = -1;

                DataGridViewRow gridRow = dgvPendingOrders.Rows[e.RowIndex];
                if (gridRow.Cells["ORDERID"]?.Value == null) return;

                if (int.TryParse(gridRow.Cells["ORDERID"].Value.ToString(), out int orderId))
                {
                    CancelPendingOrder(orderId);
                }
            }
        }

        private void button12_Click(object sender, EventArgs e)
        {
         
            ResetCartAndForm(keepOrderId: false);
            LoadProductsFromDatabase();
            LoadPendingOrders();
        
    }

        private void txtSearch_TextChanged(object sender, EventArgs e)
        {
            ApplyProductSearch(txtSearch?.Text);
        }

        private void txtSearch_Leave(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtSearch.Text))
            {
                txtSearch.Text = "Search...";     
                txtSearch.ForeColor = Color.Gray; 
            }
        }

        private void txtSearch_Enter(object sender, EventArgs e)
        {
            if (txtSearch.Text == "Search...")
            {
                txtSearch.Text = "";              
                txtSearch.ForeColor = Color.Black; 
            }
        }
        private Control GetOrderIdControl()
        {
           
            return txtOrID;
        }

        private void LockOrderIdControl()
        {
            Control ctrl = GetOrderIdControl();
            if (ctrl == null) return;

            ctrl.Visible = true;
            ctrl.BringToFront();

            if (ctrl is TextBoxBase tb)
            {
                tb.ReadOnly = true;
                tb.TabStop = false;
                tb.BackColor = System.Drawing.SystemColors.Control;
            }
        }

        private void SetOrderIdText(string value)
        {
            Control ctrl = GetOrderIdControl();
            if (ctrl == null) return;

            ctrl.Text = value ?? "";
            ctrl.Visible = true;
        }

        private void LoadNextOrderId()
        {
            using (SqlConnection conn = new SqlConnection(ConnString))
            using (SqlCommand cmd = new SqlCommand("SELECT ISNULL(MAX(ORDERID), 0) + 1 FROM dbo.ORDERS;", conn))
            {
                conn.Open();
                object result = cmd.ExecuteScalar();
                if (result != null && result != DBNull.Value)
                {
                    SetOrderIdText(result.ToString());
                }
            }
        }

        private void dgvPendingOrders_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || dgvPendingOrders == null || e.RowIndex >= dgvPendingOrders.Rows.Count)
                return;

            DataGridViewRow gridRow = dgvPendingOrders.Rows[e.RowIndex];
            if (gridRow.Cells["ORDERID"]?.Value == null)
                return;

            int orderId = Convert.ToInt32(gridRow.Cells["ORDERID"].Value);
            txtOrID.Text = gridRow.Cells["ORDERID"].Value?.ToString();
            if (cartTable == null)
                InitCartTable();
            cartTable.Clear();

            using (SqlConnection conn = new SqlConnection(ConnString))
            {
                conn.Open();

                string infoSql = @"
            SELECT TOP 1 o.ORDERID,
                         ISNULL(c.CUSTOMERNAME, N'') AS CUSTOMERNAME,
                         ISNULL(c.PHONE, N'') AS PHONE,
                         ISNULL(c.ADDRESS, N'') AS ADDRESS
            FROM dbo.ORDERS o
            LEFT JOIN dbo.CUSTOMERS c ON o.CUSTOMERID = c.CUSTOMERID
            WHERE o.ORDERID = @OrderId;";

                using (SqlCommand cmdInfo = new SqlCommand(infoSql, conn))
                {
                    cmdInfo.Parameters.Add("@OrderId", SqlDbType.Int).Value = orderId;
                    using (SqlDataReader rd = cmdInfo.ExecuteReader())
                    {
                        if (rd.Read())
                        {
                            if (txtOrID != null) txtOrID.Text = orderId.ToString();
                            if (txtname != null) txtname.Text = rd["CUSTOMERNAME"].ToString();
                            if (txtPhone != null) txtPhone.Text = rd["PHONE"].ToString();
                            if (txtAddress != null) txtAddress.Text = rd["ADDRESS"].ToString();
                        }
                    }
                }

                string detailSql = @"
            SELECT od.PRODUCTID,
                   p.PRODUCTNAME,
                   p.PRICE,
                   od.QUANTITY
            FROM dbo.ORDER_DETAILS od
            INNER JOIN dbo.PRODUCT p ON od.PRODUCTID = p.PRODUCTID
            WHERE od.ORDERID = @OrderId;";

                using (SqlCommand cmdDetail = new SqlCommand(detailSql, conn))
                {
                    cmdDetail.Parameters.Add("@OrderId", SqlDbType.Int).Value = orderId;
                    using (SqlDataReader rd = cmdDetail.ExecuteReader())
                    {
                        while (rd.Read())
                        {
                            int qty = Convert.ToInt32(rd["QUANTITY"]);
                            decimal price = Convert.ToDecimal(rd["PRICE"]);
                            DataRow r = cartTable.NewRow();
                            r["ProductId"] = Convert.ToInt32(rd["PRODUCTID"]);
                            r["ProductName"] = rd["PRODUCTNAME"].ToString();
                            r["Price"] = price;
                            r["Quantity"] = qty;
                            r["Subtotal"] = qty * price;
                            cartTable.Rows.Add(r);
                        }
                    }
                }
            }

            UpdateCartTotal();
        }

        private void label3_Click(object sender, EventArgs e)
        {

        }
    }
    }

