-- =====================================================
-- Seed Data for Subscription Plans
-- Run this script in your database to add subscription plans
-- =====================================================

USE [db42094];  -- Change to your database name if different
GO

-- Check if table exists and is empty
IF EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'Subscription_Plans')
BEGIN
    PRINT 'Subscription_Plans table found. Inserting data...'
    
    -- Clear existing data (optional - comment out if you want to keep existing plans)
    -- DELETE FROM Subscription_Plans;
    
    -- Insert Basic Plan (Monthly)
    IF NOT EXISTS (SELECT * FROM Subscription_Plans WHERE plan_name = 'Basic Monthly')
    BEGIN
        INSERT INTO Subscription_Plans (plan_name, price, duration, description)
        VALUES ('Basic Monthly', 299.00, '1 Month', 'Perfect for short-term learning needs');
        PRINT 'Inserted: Basic Monthly Plan'
    END
    
    -- Insert Premium Plan (Monthly) - MOST POPULAR
    IF NOT EXISTS (SELECT * FROM Subscription_Plans WHERE plan_name = 'Premium Monthly')
    BEGIN
        INSERT INTO Subscription_Plans (plan_name, price, duration, description)
        VALUES ('Premium Monthly', 499.00, '1 Month', 'Full access to all learning resources');
        PRINT 'Inserted: Premium Monthly Plan'
    END
    
    -- Insert Premium Plan (3 Months) - BEST VALUE
    IF NOT EXISTS (SELECT * FROM Subscription_Plans WHERE plan_name = 'Premium Quarterly')
    BEGIN
        INSERT INTO Subscription_Plans (plan_name, price, duration, description)
        VALUES ('Premium Quarterly', 1299.00, '3 Months', 'Save 13% with quarterly subscription');
        PRINT 'Inserted: Premium Quarterly Plan'
    END
    
    -- Insert Premium Plan (Annual) - MAXIMUM SAVINGS
    IF NOT EXISTS (SELECT * FROM Subscription_Plans WHERE plan_name = 'Premium Annual')
    BEGIN
        INSERT INTO Subscription_Plans (plan_name, price, duration, description)
        VALUES ('Premium Annual', 4999.00, '1 Year', 'Best value - Save 17% with annual subscription');
        PRINT 'Inserted: Premium Annual Plan'
    END
    
    -- Insert Pro Plan (for enterprises)
    IF NOT EXISTS (SELECT * FROM Subscription_Plans WHERE plan_name = 'Pro Annual')
    BEGIN
        INSERT INTO Subscription_Plans (plan_name, price, duration, description)
        VALUES ('Pro Annual', 7999.00, '1 Year', 'Enterprise features with dedicated support');
        PRINT 'Inserted: Pro Annual Plan'
    END
    
    -- Display inserted plans
    PRINT ''
    PRINT '===== Current Subscription Plans ====='
    SELECT plan_id, plan_name, price, duration, description 
    FROM Subscription_Plans
    ORDER BY price;
    
    PRINT ''
    PRINT 'SUCCESS: Subscription plans have been added to the database!'
END
ELSE
BEGIN
    PRINT 'ERROR: Subscription_Plans table not found. Please run migrations first.'
END
GO
