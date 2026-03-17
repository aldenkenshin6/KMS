# PayMongo Integration Guide

## Overview
This guide explains how to integrate PayMongo payment gateway with your KMS subscription system.

## Current Implementation Status
✅ Frontend JavaScript ready for PayMongo integration  
✅ Backend API endpoint created (`SubscribeToPlan`)  
✅ Database models configured (Subscription, Payment)  
✅ Configuration structure ready in `appsettings.json`  
⏳ PayMongo API integration (requires implementation)

---

## Step 1: Get PayMongo API Keys

1. Sign up at [PayMongo Dashboard](https://dashboard.paymongo.com/)
2. Navigate to **Developers** → **API Keys**
3. Copy your keys:
   - **Secret Key** (sk_test_... for testing, sk_live_... for production)
   - **Public Key** (pk_test_... for testing, pk_live_... for production)

4. Update `appsettings.json`:
```json
"PayMongo": {
  "SecretKey": "sk_test_your_actual_secret_key",
  "PublicKey": "pk_test_your_actual_public_key",
  "WebhookSecret": "whsec_your_webhook_secret"
}
```

---

## Step 2: Install PayMongo SDK (Optional)

You can use either:
- **Option A**: Direct HTTP calls using HttpClient (current approach)
- **Option B**: Install PayMongo.NET package (if available)

For Option A, add this to your controller:
```csharp
private readonly IConfiguration _configuration;
private readonly HttpClient _httpClient;

// Add to constructor
public StudentController(KMS_Context context, Session session, IConfiguration configuration)
{
    _context = context;
    _session = session;
    _configuration = configuration;
    _httpClient = new HttpClient();
}
```

---

## Step 3: Create PayMongo Checkout Session

Add this method to `StudentController.cs`:

```csharp
private async Task<PayMongoCheckoutResponse?> CreatePayMongoCheckout(decimal amount, string planName, int userId)
{
    var secretKey = _configuration["PayMongo:SecretKey"];
    var baseUrl = "https://api.paymongo.com/v1";
    
    // Encode secret key for Basic Auth
    var authToken = Convert.ToBase64String(System.Text.Encoding.ASCII.GetBytes($"{secretKey}:"));
    _httpClient.DefaultRequestHeaders.Authorization = 
        new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", authToken);

    // Create checkout session payload
    var payload = new
    {
        data = new
        {
            attributes = new
            {
                line_items = new[]
                {
                    new
                    {
                        name = planName,
                        amount = (int)(amount * 100), // Convert to centavos
                        currency = "PHP",
                        quantity = 1
                    }
                },
                payment_method_types = new[] { "card", "gcash", "paymaya" },
                success_url = $"{Request.Scheme}://{Request.Host}/Student/SubscriptionSuccess?userId={userId}",
                cancel_url = $"{Request.Scheme}://{Request.Host}/Student/Subscriptions",
                description = $"Subscription to {planName}"
            }
        }
    };

    var content = new StringContent(
        System.Text.Json.JsonSerializer.Serialize(payload),
        System.Text.Encoding.UTF8,
        "application/json"
    );

    var response = await _httpClient.PostAsync($"{baseUrl}/checkout_sessions", content);
    
    if (response.IsSuccessStatusCode)
    {
        var jsonResponse = await response.Content.ReadAsStringAsync();
        var checkoutData = System.Text.Json.JsonSerializer.Deserialize<PayMongoCheckoutResponse>(jsonResponse);
        return checkoutData;
    }

    return null;
}

// Response model
public class PayMongoCheckoutResponse
{
    public PayMongoCheckoutData? data { get; set; }
}

public class PayMongoCheckoutData
{
    public string? id { get; set; }
    public PayMongoCheckoutAttributes? attributes { get; set; }
}

public class PayMongoCheckoutAttributes
{
    public string? checkout_url { get; set; }
    public string? payment_intent_id { get; set; }
}
```

---

## Step 4: Update SubscribeToPlan Action

Replace the current demo implementation:

```csharp
[HttpPost]
public async Task<IActionResult> SubscribeToPlan([FromBody] SubscriptionRequest request)
{
    try
    {
        if (_session.IsLogin == false)
        {
            return Json(new { success = false, message = "Please login to subscribe" });
        }

        var userId = _session.UserId;

        // Validate plan
        var plan = await _context.Subscription_Plans.FindAsync(request.PlanId);
        if (plan == null)
        {
            return Json(new { success = false, message = "Invalid subscription plan" });
        }

        // Check existing subscription
        var existingSubscription = await _context.Subscriptions
            .FirstOrDefaultAsync(s => s.user_id == userId && s.status == "Active" && s.end_date >= DateTime.Now);

        if (existingSubscription != null)
        {
            return Json(new { success = false, message = "You already have an active subscription" });
        }

        // Create PayMongo checkout session
        var checkoutSession = await CreatePayMongoCheckout(request.Amount, request.PlanName, userId);
        
        if (checkoutSession?.data?.attributes?.checkout_url == null)
        {
            return Json(new { success = false, message = "Failed to create payment session" });
        }

        // Store pending subscription info in session or temp table
        // This will be completed after payment confirmation via webhook

        return Json(new
        {
            success = true,
            message = "Redirecting to payment...",
            checkoutUrl = checkoutSession.data.attributes.checkout_url
        });
    }
    catch (Exception ex)
    {
        return Json(new { success = false, message = "An error occurred: " + ex.Message });
    }
}
```

---

## Step 5: Create Success/Webhook Handlers

Add these actions to handle payment confirmation:

```csharp
// Success page after payment
public async Task<IActionResult> SubscriptionSuccess(int userId, string? sessionId)
{
    // Verify payment with PayMongo API using sessionId
    // Then activate subscription
    
    ViewBag.Message = "Payment received! Your subscription is being processed.";
    return View();
}

// Webhook endpoint for PayMongo events
[HttpPost]
public async Task<IActionResult> PayMongoWebhook()
{
    try
    {
        using var reader = new StreamReader(Request.Body);
        var webhookBody = await reader.ReadToEndAsync();
        
        // Verify webhook signature
        var signature = Request.Headers["PayMongo-Signature"].FirstOrDefault();
        var webhookSecret = _configuration["PayMongo:WebhookSecret"];
        
        // Verify signature matches (implement signature verification)
        
        // Parse webhook data
        var webhookData = System.Text.Json.JsonSerializer.Deserialize<PayMongoWebhookData>(webhookBody);
        
        if (webhookData?.data?.attributes?.type == "checkout_session.payment.paid")
        {
            // Extract payment details
            var checkoutSessionId = webhookData.data.attributes.data?.id;
            
            // Create subscription in database
            // This is where you activate the subscription after confirmed payment
            
            return Ok();
        }
        
        return Ok();
    }
    catch (Exception ex)
    {
        return StatusCode(500, ex.Message);
    }
}
```

---

## Step 6: Configure Webhook in PayMongo Dashboard

1. Go to PayMongo Dashboard → **Developers** → **Webhooks**
2. Click **Create Webhook**
3. Set URL: `https://your-domain.com/Student/PayMongoWebhook`
4. Select Events:
   - `checkout_session.payment.paid`
   - `payment.paid`
   - `payment.failed`
5. Save and copy the **Webhook Secret** to appsettings.json

---

## Step 7: Testing

### Test Mode (using demo subscription without payment):
Current implementation activates subscription immediately for testing.

### Live Mode (with PayMongo):
1. Use test card numbers from [PayMongo Docs](https://developers.paymongo.com/docs/testing)
   - Success: `4343 4343 4343 4345`
   - Declined: `4571 7360 0000 0003`
2. Test GCash/PayMaya in sandbox mode
3. Check webhook logs in PayMongo dashboard

---

## Step 8: Go Live Checklist

- [ ] Replace `sk_test_` with `sk_live_` keys
- [ ] Replace `pk_test_` with `pk_live_` keys  
- [ ] Update webhook URL to production domain
- [ ] Test all payment methods (Card, GCash, PayMaya)
- [ ] Implement proper error handling and logging
- [ ] Set up email notifications for subscription events
- [ ] Add subscription renewal reminders
- [ ] Implement subscription cancellation flow

---

## Security Best Practices

1. **Never expose Secret Key** - Keep in appsettings.json, never in frontend
2. **Verify Webhook Signatures** - Always validate PayMongo webhook signatures
3. **Use HTTPS** - PayMongo requires HTTPS for webhooks
4. **Validate Amount** - Always verify payment amount matches subscription price
5. **Idempotency** - Handle duplicate webhook events gracefully

---

## Payment Methods Supported

- 💳 **Credit/Debit Cards** (Visa, Mastercard, JCB)
- 📱 **GCash** (E-wallet)
- 💰 **PayMaya** (E-wallet)
- 🏦 **Online Banking** (via Instapay/Pesonet)

---

## Resources

- [PayMongo API Documentation](https://developers.paymongo.com/docs)
- [PayMongo Checkout Guide](https://developers.paymongo.com/docs/accepting-checkout-payments)
- [PayMongo Webhooks](https://developers.paymongo.com/docs/webhooks)
- [Test Cards](https://developers.paymongo.com/docs/testing)

---

## Current Behavior (Demo Mode)

Since PayMongo integration is not yet implemented:
1. Users click "Subscribe Now" → Modal appears
2. Click "Confirm & Pay" → JavaScript calls SubscribeToPlan endpoint
3. Backend creates subscription with "Active" status immediately
4. Payment record created with "Completed" status
5. User redirected back to subscription page with active subscription

**This is for TESTING ONLY. Implement Steps 3-6 for production use.**

---

## Support

For PayMongo support:
- Email: support@paymongo.com
- Documentation: https://developers.paymongo.com
- Community: https://community.paymongo.com

For code issues, check the detailed comments in `StudentController.cs` → `SubscribeToPlan` action.
