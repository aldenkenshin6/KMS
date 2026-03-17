# PayMongo Integration Setup Guide

## ✅ Completed Setup

Your PayMongo integration is now **fully implemented**! Here's what has been configured:

### 1. **Configuration (appsettings.json)**
```json
"PayMongo": {
  "SecretKey": "sk_test_*************************",
  "PublicKey": "pk_test_*************************",
  "WebhookSecret": "hook_************************"
}
```

### 2. **Backend Implementation**
- ✅ `IHttpClientFactory` registered in Program.cs
- ✅ `StudentController` constructor updated with PayMongo dependencies
- ✅ `SubscribeToPlan` action creates Pending subscriptions and calls PayMongo API
- ✅ `CreatePayMongoCheckout` method implements PayMongo Checkout Session API
- ✅ `PayMongoWebhook` endpoint handles payment confirmation webhooks
- ✅ `PaymentSuccess` page displays success message after payment

### 3. **Frontend Integration**
- ✅ Subscriptions.cshtml prepared with AJAX call to subscribe
- ✅ JavaScript redirects to PayMongo checkout URL
- ✅ Confirmation modal displays plan details before payment

## 🔧 Required Setup Steps

### Step 1: Populate Database with Subscription Plans

Run the SQL script `SeedSubscriptionPlans.sql` in your database to add subscription plans:

**Using SSMS or Azure Data Studio:**
1. Open SQL Management Studio or Azure Data Studio
2. Connect to: `db42094.public.databaseasp.net`
3. Select database: `db42094`
4. Open `SeedSubscriptionPlans.sql`
5. Execute the script
6. Verify: Run `SELECT * FROM Subscription_Plans` - you should see 5 plans

**Expected Plans:**
- Basic Monthly: ₱299
- Premium Monthly: ₱499 (Most Popular)
- Premium Quarterly: ₱1,299
- Premium Annual: ₱4,999
- Pro Annual: ₱7,999

### Step 2: Configure PayMongo Webhook

To receive payment confirmations, configure PayMongo webhook in your dashboard:

1. **Login to PayMongo Dashboard**: https://dashboard.paymongo.com/
2. **Navigate to Webhooks**: Developers → Webhooks
3. **Create New Webhook**:
   - **URL**: `https://yourdomain.com/Student/PayMongoWebhook`
   - **Events**: Check `checkout_session.payment.paid`
   - **Secret**: Use the webhook secret from appsettings.json

**For Local Testing:**
- Use **ngrok** to expose localhost: `ngrok http 5000`
- Copy the ngrok URL: `https://abc123.ngrok.io`
- Set webhook URL: `https://abc123.ngrok.io/Student/PayMongoWebhook`

### Step 3: Test Payment Flow

#### Test Card Details (PayMongo Test Mode)
- **Card Number**: 4343 4343 4343 4345
- **Expiry**: Any future date (e.g., 12/25)
- **CVC**: Any 3 digits (e.g., 123)
- **Name**: Any name

#### Testing Steps:
1. **Run application** from Visual Studio
2. **Login as Student**
3. **Navigate to Subscriptions page**: Click "Upgrade to Premium" from dashboard
4. **Select a plan**: Click "Subscribe" on any paid plan
5. **Confirm subscription**: Review details in modal and click "Confirm & Pay"
6. **PayMongo Checkout**: You'll be redirected to PayMongo payment page
7. **Enter test card**: Use test card details above
8. **Complete payment**: Click "Pay" on PayMongo
9. **Success redirect**: You'll be redirected back to PaymentSuccess page
10. **Verify database**:
    ```sql
    SELECT * FROM Subscriptions WHERE status = 'Active'
    SELECT * FROM Payments WHERE payment_status = 'Completed'
    ```

## 📋 Payment Flow Overview

```
User selects plan
    ↓
Frontend: AJAX call to /Student/SubscribeToPlan
    ↓
Backend: Creates Pending subscription & payment
    ↓
Backend: Calls PayMongo Checkout Session API
    ↓
PayMongo: Returns checkout_url
    ↓
Frontend: Redirects to PayMongo checkout page
    ↓
User: Enters payment details
    ↓
PayMongo: Processes payment
    ↓
PayMongo: Sends webhook to /Student/PayMongoWebhook
    ↓
Backend: Webhook activates subscription
    ↓
PayMongo: Redirects user to success_url
    ↓
Backend: PaymentSuccess page displays confirmation
```

## 🔍 Payment Methods Supported

The integration supports:
- 💳 **Credit/Debit Cards** (Visa, Mastercard)
- 📱 **GCash**
- 💰 **PayMaya**
- 🚗 **GrabPay**

PayMongo automatically displays available methods in the checkout page.

## 🐛 Troubleshooting

### Issue: Subscription stays "Pending" after payment

**Cause**: Webhook not configured or not firing

**Solution**:
1. Check webhook configuration in PayMongo dashboard
2. Verify webhook URL is accessible (use ngrok for localhost)
3. Check application logs for webhook errors:
   ```
   [StudentController] PayMongo Webhook Received: {...}
   [StudentController] Subscription activated for user X via webhook
   ```

### Issue: Checkout session creation fails

**Cause**: Invalid API credentials or request format

**Solution**:
1. Verify Secret Key in appsettings.json
2. Check application logs for PayMongo API errors:
   ```
   [StudentController] PayMongo API Error: 401 - Unauthorized
   ```
3. Ensure test keys start with `sk_test_` and `pk_test_`

### Issue: User sees "Something went wrong" on success page

**Cause**: Subscription not found or already processed

**Solution**:
1. Check database for subscription record
2. Verify userId and planId match between checkout and callback
3. Check application logs for PaymentSuccess errors

## 📊 Database Schema

### Subscription_Plans Table
```sql
plan_id INT PRIMARY KEY
plan_name NVARCHAR(100)
price DECIMAL(18,2)
duration NVARCHAR(50)
description NVARCHAR(500)
```

### Subscriptions Table
```sql
subscription_id INT PRIMARY KEY
user_id INT FOREIGN KEY
plan_id INT FOREIGN KEY
start_date DATETIME
end_date DATETIME
status NVARCHAR(20) -- 'Pending' or 'Active'
```

### Payments Table
```sql
payment_id INT PRIMARY KEY
subscription_id INT FOREIGN KEY
amount DECIMAL(18,2)
payment_method NVARCHAR(50)
payment_date DATETIME
payment_status NVARCHAR(20) -- 'Pending' or 'Completed'
```

## 🚀 Going Live (Production)

When ready to accept real payments:

1. **Switch to Live API Keys**:
   - Login to PayMongo Dashboard
   - Copy **Live Secret Key** and **Live Public Key**
   - Update appsettings.json with live keys
   - Live keys start with `sk_live_` and `pk_live_`

2. **Update Webhook**:
   - Create new webhook with production URL
   - Use HTTPS domain (required for live mode)

3. **Test thoroughly**:
   - Use small amounts for initial testing
   - Verify webhooks fire correctly
   - Confirm subscriptions activate properly

## 📧 Support

**PayMongo Support**: support@paymongo.com
**PayMongo Documentation**: https://developers.paymongo.com/docs

## 🎉 You're All Set!

Your subscription system with PayMongo integration is ready to use. Follow the setup steps above to complete the configuration and start accepting payments!

**Next Steps:**
1. ✅ Run `SeedSubscriptionPlans.sql` to populate plans
2. ✅ Configure webhook in PayMongo dashboard
3. ✅ Test with test card: 4343 4343 4343 4345
4. ✅ Monitor logs for any issues

Happy coding! 🚀
