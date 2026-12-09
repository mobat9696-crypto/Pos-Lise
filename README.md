# 🚀 Render.com License Server - Complete Setup Guide

## ✅ Why Render?

- **No CLI needed** - Everything in web browser
- **No credit card required**
- **Free tier: 750 hours/month**
- **Automatic HTTPS**
- **Easy database management**

---

## 📋 Step-by-Step Setup (5 Minutes)

### **Step 1: Create Licenses First (1 minute)**

```powershell
cd LicenseAdmin
dotnet run
```

- Choose option **1** (Create New License)
- Customer name: **Test Customer**
- Email: **test@example.com**
- License type: **2** (Professional)
- Duration: **1** year

**✅ Save the license key!** (e.g., `PRO-3-111-20271209-ABC123DEF456`)

This creates `licenses.db` in the `LicenseAdmin` folder.

---

### **Step 2: Sign Up at Render.com (30 seconds)**

1. Go to: **https://render.com**
2. Click **"Get Started for Free"**
3. Sign up with **GitHub** or **Email** (no credit card needed)

---

### **Step 3: Create Web Service (2 minutes)**

1. Click **"New +"** → **"Web Service"**

2. Connect your code:
   - **Option A:** If you have GitHub repo, click "Connect repository"
   - **Option B:** Click "Public Git repository" (we'll upload manually)

3. Fill in the configuration:

| Field | Value |
|-------|-------|
| **Name** | `pos-license-server` |
| **Region** | **Frankfurt** (closest to Algeria) |
| **Branch** | `main` |
| **Root Directory** | Leave blank |
| **Runtime** | **.NET** |
| **Build Command** | `dotnet build -c Release` |
| **Start Command** | `dotnet bin/Release/net8.0/LicenseServer.dll` |
| **Instance Type** | **Free** |

---

### **Step 4: Add Environment Variables**

Before clicking "Create Web Service", scroll to **Environment Variables**:

Click **"+ Add Environment Variable"** three times:

1. **API_SECRET_KEY**
   ```
   Kx8mP3nQ7rT2vY9wZ4bC6dF1gH5jL0sN
   ```

2. **DATABASE_PATH**
   ```
   /opt/render/project/src/licenses.db
   ```

3. **PORT**
   ```
   10000
   ```

---

### **Step 5: Deploy**

1. Click **"Create Web Service"**
2. Wait 2-3 minutes for deployment
3. You'll see build logs in real-time
4. When done, you'll see: **"Your service is live 🎉"**

---

### **Step 6: Upload Database**

After deployment, upload your `licenses.db`:

**Method A: Using Render Shell (Easiest)**

1. In your service dashboard, click **"Shell"** tab
2. Wait for shell to load
3. Click **"Upload File"** button
4. Select your `licenses.db` from: `C:\Users\medb\source\repos\WpfApp2\LicenseAdmin\licenses.db`
5. Wait for upload to complete

**Method B: Include in Deployment**

If using GitHub:
1. Copy `licenses.db` to `LicenseServerRender` folder
2. Commit and push
3. Render auto-deploys

---

### **Step 7: Get Your URL**

1. At the top of your service dashboard, you'll see your URL
2. Copy it (e.g., `https://pos-license-server.onrender.com`)

---

### **Step 8: Update Your WPF App**

Edit: **`WpfApp2\Services\LicensingService.cs`** (lines 36-37)

```csharp
// BEFORE:
private const string LICENSE_SERVER_URL = "https://YOUR-FUNCTION-APP.azurewebsites.net/api";
private const string API_SECRET_KEY = "CHANGE-THIS-TO-MATCH-SERVER-KEY";

// AFTER (use YOUR actual Render URL):
private const string LICENSE_SERVER_URL = "https://pos-license-server.onrender.com/api";
private const string API_SECRET_KEY = "Kx8mP3nQ7rT2vY9wZ4bC6dF1gH5jL0sN";
```

**Save and rebuild:**
```powershell
cd WpfApp2
dotnet build
```

---

## ✅ Test Everything

### **1. Test Server (from browser)**

Go to: `https://pos-license-server.onrender.com`

You should see:
```json
{
  "status": "OK",
  "service": "Modern POS License Server",
  "version": "1.0"
}
```

---

### **2. Test in Your WPF App**

1. Run **WpfApp2**
2. Login as **admin** / **admin123**
3. Click **Settings** (⚙️ icon)
4. Scroll to **"License Activation"**
5. Paste the license key from Step 1
6. Click **"Activate License"**

**Expected:** ✅ **"License activated successfully!"**

---

## 🎯 Daily Usage

### **Create New License for Customer**

```powershell
cd LicenseAdmin
dotnet run
```

- Option **1**: Create New License
- Send the license key to your customer

### **Upload New Licenses to Render**

After creating licenses:

1. Go to Render dashboard → Your service
2. Click **"Shell"** tab
3. Click **"Upload File"**
4. Upload the new `licenses.db`
5. Click **"Manual Deploy"** → **"Deploy latest commit"** (to restart with new DB)

---

## 📊 Manage Licenses

```powershell
cd LicenseAdmin
dotnet run
```

- **1**: Create new license
- **2**: View all licenses
- **3**: View license details
- **4**: Revoke license (block piracy)
- **5**: View active computers
- **6**: Transfer license (deactivate old computer)

---

## 💰 Render Free Tier

**What you get FREE (forever):**
- 750 hours/month runtime
- 100GB bandwidth/month
- Automatic HTTPS
- Perfect for 100-500 customers

**Limitations:**
- App sleeps after 15 minutes of inactivity
- First request wakes it up (5-10 seconds)
- After that, it's fast

**Estimated costs:**
- 0-500 customers: **$0/month** ✅
- 500-1000 customers: **$7/month** (Starter plan - no sleep)

---

## 🛠️ Troubleshooting

### **Problem: "Cannot connect to license server"**

**Solutions:**
1. Check if Render service is running (dashboard should say "Live")
2. Verify URL in `LicensingService.cs` matches your Render URL
3. Test URL in browser: `https://your-app.onrender.com`

---

### **Problem: "Invalid API key"**

**Solution:**
- Render Dashboard → Your service → Environment
- Check `API_SECRET_KEY` = `Kx8mP3nQ7rT2vY9wZ4bC6dF1gH5jL0sN`
- Compare with `LicensingService.cs` line 37
- **They must match exactly**

---

### **Problem: "License not found"**

**Cause:** Database not uploaded to Render

**Solution:**
1. Render Dashboard → Shell tab
2. Upload `licenses.db` file
3. Restart service

---

### **Problem: Server is slow on first request**

**Cause:** Free tier apps sleep after 15 minutes of inactivity

**Solution:** This is normal behavior. After first request (5-10 sec), it stays fast.

**To prevent sleeping:** Upgrade to Starter plan ($7/month)

---

### **Problem: Build failed**

**Check these:**
1. Render Dashboard → Logs tab
2. Look for red error messages
3. Common issues:
   - Wrong .NET version (should be 8.0)
   - Missing packages (run `dotnet restore` locally first)

---

## 🔄 Update Database After Adding Licenses

Whenever you create new licenses:

**Option 1: Upload via Shell (Recommended)**
```
Render Dashboard → Shell → Upload File → licenses.db
Then: Manual Deploy → Deploy latest commit
```

**Option 2: GitHub Auto-Deploy**
If using GitHub:
```powershell
copy LicenseAdmin\licenses.db LicenseServerRender\
git add LicenseServerRender\licenses.db
git commit -m "Update licenses"
git push
```
Render auto-deploys on push.

---

## 📈 Upgrade When Needed

**Signs you need Starter plan ($7/month):**
- More than 500 active customers
- Need 24/7 always-on (no sleep)
- Need faster response times

**How to upgrade:**
1. Render Dashboard → Your service
2. Click your instance type
3. Choose **"Starter"**
4. Confirm

---

## 🔐 Security Checklist

- [x] API_SECRET_KEY is random 32+ characters
- [x] HTTPS enabled (Render does this automatically)
- [x] Not sharing API key publicly
- [x] Backing up `licenses.db` regularly
- [x] Not committing secrets to public GitHub

---

## 🎉 You're Done!

**Your setup:**
✅ License server running on Render (free)  
✅ Online activation working  
✅ Hardware-bound licenses (prevents sharing)  
✅ 7-day offline grace period  
✅ Admin tool to manage licenses  

**Key URLs:**
- **Server:** `https://pos-license-server.onrender.com`
- **Dashboard:** https://dashboard.render.com
- **Admin Tool:** `cd LicenseAdmin; dotnet run`

**To give licenses to customers:**
1. Run `LicenseAdmin` → Create License
2. Upload `licenses.db` to Render
3. Send license key to customer via email/WhatsApp
4. Customer activates in Settings → License Activation

---

**Need help?** Check the Render docs: https://render.com/docs

**Setup time:** 5 minutes  
**Cost:** $0/month  
**Maintenance:** Upload database when adding licenses
