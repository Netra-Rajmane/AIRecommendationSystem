-- =============================================
-- NeoShop AI - Database Setup Script
-- Run this in SQL Server Management Studio
-- =============================================

USE master;
GO

IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = 'NeoShopDB')
    CREATE DATABASE NeoShopDB;
GO

USE NeoShopDB;
GO

-- =============================================
-- USERS TABLE
-- =============================================
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='Users' AND xtype='U')
CREATE TABLE Users (
    UserID      INT IDENTITY(1,1) PRIMARY KEY,
    Name        NVARCHAR(100) NOT NULL,
    Email       NVARCHAR(150) NOT NULL UNIQUE,
    Password    NVARCHAR(256) NOT NULL,  -- SHA256 hashed
    Role        NVARCHAR(20) NOT NULL DEFAULT 'User', -- 'User' or 'Admin'
    CreatedAt   DATETIME NOT NULL DEFAULT GETDATE()
);
GO

-- =============================================
-- PRODUCTS TABLE
-- =============================================
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='Products' AND xtype='U')
CREATE TABLE Products (
    ProductID   INT IDENTITY(1,1) PRIMARY KEY,
    Name        NVARCHAR(200) NOT NULL,
    Category    NVARCHAR(100) NOT NULL,
    Price       DECIMAL(10,2) NOT NULL,
    Description NVARCHAR(MAX),
    ImageURL    NVARCHAR(500),
    Stock       INT NOT NULL DEFAULT 0,
    Badge       NVARCHAR(50),  -- 'New', 'Trending', 'Sale', NULL
    Discount    INT DEFAULT 0, -- percentage discount
    CreatedAt   DATETIME NOT NULL DEFAULT GETDATE()
);
GO

-- =============================================
-- ORDERS TABLE
-- =============================================
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='Orders' AND xtype='U')
CREATE TABLE Orders (
    OrderID     INT IDENTITY(1,1) PRIMARY KEY,
    UserID      INT NOT NULL,
    OrderDate   DATETIME NOT NULL DEFAULT GETDATE(),
    TotalAmount DECIMAL(10,2) NOT NULL,
    Status      NVARCHAR(50) NOT NULL DEFAULT 'Pending',
    Address     NVARCHAR(500),
    CONSTRAINT FK_Orders_Users FOREIGN KEY (UserID) REFERENCES Users(UserID)
);
GO

-- =============================================
-- ORDER ITEMS TABLE
-- =============================================
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='OrderItems' AND xtype='U')
CREATE TABLE OrderItems (
    OrderItemID INT IDENTITY(1,1) PRIMARY KEY,
    OrderID     INT NOT NULL,
    ProductID   INT NOT NULL,
    Quantity    INT NOT NULL,
    Price       DECIMAL(10,2) NOT NULL,
    CONSTRAINT FK_OrderItems_Orders FOREIGN KEY (OrderID) REFERENCES Orders(OrderID),
    CONSTRAINT FK_OrderItems_Products FOREIGN KEY (ProductID) REFERENCES Products(ProductID)
);
GO

-- =============================================
-- WISHLIST TABLE
-- =============================================
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='Wishlist' AND xtype='U')
CREATE TABLE Wishlist (
    WishlistID  INT IDENTITY(1,1) PRIMARY KEY,
    UserID      INT NOT NULL,
    ProductID   INT NOT NULL,
    AddedAt     DATETIME NOT NULL DEFAULT GETDATE(),
    CONSTRAINT FK_Wishlist_Users FOREIGN KEY (UserID) REFERENCES Users(UserID),
    CONSTRAINT FK_Wishlist_Products FOREIGN KEY (ProductID) REFERENCES Products(ProductID),
    CONSTRAINT UQ_Wishlist UNIQUE (UserID, ProductID)
);
GO

-- =============================================
-- RECENTLY VIEWED TABLE
-- =============================================
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='RecentlyViewed' AND xtype='U')
CREATE TABLE RecentlyViewed (
    ViewID      INT IDENTITY(1,1) PRIMARY KEY,
    UserID      INT NOT NULL,
    ProductID   INT NOT NULL,
    ViewedAt    DATETIME NOT NULL DEFAULT GETDATE(),
    CONSTRAINT FK_RecentlyViewed_Users FOREIGN KEY (UserID) REFERENCES Users(UserID),
    CONSTRAINT FK_RecentlyViewed_Products FOREIGN KEY (ProductID) REFERENCES Products(ProductID)
);
GO

-- =============================================
-- SEED: Admin User (Password: Admin@123)
-- SHA256 of "Admin@123"
-- =============================================
IF NOT EXISTS (SELECT * FROM Users WHERE Email = 'admin@neoshop.com')
INSERT INTO Users (Name, Email, Password, Role)
VALUES ('Admin', 'admin@neoshop.com', 'e86f78a8a3caf0b60d8e74e5942aa6d86dc150cd3c03338aef25b7d2d7e3acc7', 'Admin');
GO

-- =============================================
-- SEED: Sample Products
-- =============================================
IF NOT EXISTS (SELECT * FROM Products WHERE Name = 'iPhone 15 Pro Max')
BEGIN
    INSERT INTO Products (Name, Category, Price, Description, ImageURL, Stock, Badge, Discount) VALUES
    ('iPhone 15 Pro Max', 'Electronics', 1199.99, 'The most powerful iPhone ever with A17 Pro chip, titanium design, and a 48MP camera system.', 'https://images.unsplash.com/photo-1695048133142-1a20484d2569?w=600', 50, 'New', 0),
    ('Samsung Galaxy S24 Ultra', 'Electronics', 1099.99, 'Galaxy AI is here. The ultimate Galaxy experience with built-in S Pen and 200MP camera.', 'https://images.unsplash.com/photo-1610945415295-d9bbf067e59c?w=600', 40, 'Trending', 10),
    ('Sony WH-1000XM5', 'Electronics', 349.99, 'Industry-leading noise canceling headphones with 30-hour battery life and crystal clear calls.', 'https://images.unsplash.com/photo-1505740420928-5e560c06d30e?w=600', 100, 'Sale', 20),
    ('MacBook Pro 16"', 'Electronics', 2499.99, 'Supercharged by M3 Pro or M3 Max chip. Up to 22 hours battery life. Liquid Retina XDR display.', 'https://images.unsplash.com/photo-1517336714731-489689fd1ca8?w=600', 30, 'New', 0),
    ('Nike Air Max 270', 'Fashion', 149.99, 'The Nike Air Max 270 delivers unrivaled, all-day comfort with its large Air unit.', 'https://images.unsplash.com/photo-1542291026-7eec264c27ff?w=600', 200, 'Trending', 15),
    ('Adidas Ultraboost 23', 'Fashion', 189.99, 'Experience incredible energy return with the Boost midsole and Primeknit+ upper.', 'https://images.unsplash.com/photo-1608231387042-66d1773070a5?w=600', 150, NULL, 0),
    ('Levi''s 501 Original Jeans', 'Fashion', 79.99, 'The original straight fit jean. Sits at waist, straight through hip and thigh.', 'https://images.unsplash.com/photo-1542272604-787c3835535d?w=600', 300, 'Sale', 25),
    ('The Alchemist - Paulo Coelho', 'Books', 14.99, 'A magical story about following your dreams and listening to your heart.', 'https://images.unsplash.com/photo-1544947950-fa07a98d237f?w=600', 500, NULL, 0),
    ('Atomic Habits - James Clear', 'Books', 18.99, 'An easy and proven way to build good habits and break bad ones.', 'https://images.unsplash.com/photo-1589829085413-56de8ae18c73?w=600', 400, 'Trending', 0),
    ('Dyson V15 Detect', 'Home & Living', 699.99, 'Reveals the dust you cannot see. Laser detects microscopic dust on hard floors.', 'https://images.unsplash.com/photo-1558618666-fcd25c85cd64?w=600', 60, 'New', 0),
    ('IKEA KALLAX Shelf', 'Home & Living', 129.99, 'Versatile shelving unit that can be used as a room divider or TV bench.', 'https://images.unsplash.com/photo-1555041469-a586c61ea9bc?w=600', 80, NULL, 10),
    ('Instant Pot Duo 7-in-1', 'Home & Living', 89.99, 'Replaces 7 kitchen appliances. Pressure cooker, slow cooker, rice cooker and more.', 'https://images.unsplash.com/photo-1585515320310-259814833e62?w=600', 120, 'Sale', 30),
    ('Whey Protein Gold Standard', 'Sports', 59.99, '24g of protein per serving. The world''s best-selling whey protein powder.', 'https://images.unsplash.com/photo-1593095948071-474c5cc2989d?w=600', 250, 'Trending', 0),
    ('Yoga Mat Premium', 'Sports', 39.99, 'Non-slip, eco-friendly yoga mat with alignment lines. 6mm thick for joint support.', 'https://images.unsplash.com/photo-1601925228008-f5e4c5e5e5e5?w=600', 180, NULL, 0),
    ('Apple Watch Series 9', 'Electronics', 399.99, 'The most advanced Apple Watch. Double tap gesture, brighter display, carbon neutral.', 'https://images.unsplash.com/photo-1546868871-7041f2a55e12?w=600', 75, 'New', 0),
    ('iPad Pro 12.9"', 'Electronics', 1099.99, 'Supercharged by M2 chip. Ultra Retina XDR display. Works with Apple Pencil.', 'https://images.unsplash.com/photo-1544244015-0df4b3ffc6b0?w=600', 45, NULL, 5),
    ('Canon EOS R6 Mark II', 'Electronics', 2499.99, '40fps continuous shooting, 6K RAW video, and advanced subject detection AF.', 'https://images.unsplash.com/photo-1516035069371-29a1b244cc32?w=600', 25, 'New', 0),
    ('Gaming Chair Pro', 'Home & Living', 299.99, 'Ergonomic gaming chair with lumbar support, adjustable armrests, and reclining back.', 'https://images.unsplash.com/photo-1598550476439-6847785fcea6?w=600', 90, 'Trending', 0),
    ('Python Crash Course', 'Books', 39.99, 'A hands-on, project-based introduction to programming. Perfect for beginners.', 'https://images.unsplash.com/photo-1515879218367-8466d910aaa4?w=600', 350, NULL, 0),
    ('Running Shoes Pro', 'Sports', 129.99, 'Lightweight, breathable running shoes with responsive cushioning for long distances.', 'https://images.unsplash.com/photo-1542291026-7eec264c27ff?w=600', 160, 'Sale', 20);
END
GO

PRINT 'NeoShop AI Database setup complete!';
GO
