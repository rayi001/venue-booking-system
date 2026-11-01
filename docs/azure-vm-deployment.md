# Deploying the Venue Booking System to an Azure VM

This guide deploys the complete .NET 8 application to one Ubuntu Azure VM using Docker Compose:

```text
Azure VM
├── VenueBookingSystem.Api
├── VenueBookingSystem.Web
└── MySQL
```

This setup is suitable for an academic demonstration. Azure for Students credits and eligible VM sizes vary by subscription and region.

## 1. Activate Azure for Students

1. Open the [Azure Portal](https://portal.azure.com).
2. Sign in with your student account.
3. Open **Subscriptions**.
4. Confirm that your **Azure for Students** subscription is active.
5. Note the subscription name.

Delete the VM and its related resources after the demonstration to avoid unnecessary credit usage.

## 2. Create an Ubuntu virtual machine

In the Azure Portal:

1. Select **Create a resource**.
2. Search for **Virtual machine**.
3. Select **Create > Azure virtual machine**.
4. Configure the **Basics** tab:

   | Setting | Recommended value |
   |---|---|
   | Subscription | Azure for Students |
   | Resource group | `venue-booking-rg` |
   | Virtual machine name | `venue-booking-vm` |
   | Region | A nearby region with student quota |
   | Image | Ubuntu Server 22.04 LTS |
   | Size | `Standard_B1s` or the smallest eligible B-series size |
   | Authentication type | SSH public key |
   | Username | `azureuser` |
   | SSH public key source | Generate new key pair |

5. For inbound ports, allow:

   - `SSH (22)`
   - `HTTP (80)`
   - `HTTPS (443)`
   - Custom TCP `5000`
   - Custom TCP `5298`

   Ports `5000` and `5298` are acceptable for a temporary demonstration. A production deployment should expose only ports `80` and `443` through a reverse proxy.

6. Select **Review + create**.
7. Select **Create**.
8. Download the generated `.pem` SSH private key.

Keep the private key secure. Do not commit it to GitHub.

## 3. Obtain the VM public IP address

After deployment:

1. Open the VM in the Azure Portal.
2. Find **Public IP address**.
3. Copy the address.

Example:

```text
20.10.30.40
```

A static public IP is recommended if the address must remain stable after VM restarts.

## 4. Connect to the VM

On Windows, open PowerShell and run:

```powershell
ssh -i C:\path\to\your-key.pem azureuser@20.10.30.40
```

If PowerShell reports that the key permissions are too open, run:

```powershell
icacls C:\path\to\your-key.pem /inheritance:r
icacls C:\path\to\your-key.pem /grant:r "$($env:USERNAME):(R)"
```

Then retry the SSH command.

## 5. Install Docker and Git

Run these commands inside the VM:

```sh
sudo apt-get update
sudo apt-get upgrade -y
sudo apt-get install -y ca-certificates curl git openssl
curl -fsSL https://get.docker.com | sudo sh
sudo usermod -aG docker "$USER"
```

Log out:

```sh
exit
```

Reconnect to the VM:

```powershell
ssh -i C:\path\to\your-key.pem azureuser@20.10.30.40
```

Verify the installation:

```sh
docker --version
docker compose version
```

## 6. Clone the GitHub repository

Inside the VM:

```sh
sudo mkdir -p /opt/venue-booking-system
sudo chown "$USER":"$USER" /opt/venue-booking-system
git clone https://github.com/rayi001/venue-booking-system.git /opt/venue-booking-system
cd /opt/venue-booking-system
```

For a private repository, use a GitHub deploy key or personal access token. Do not place a token directly in a committed file or shell history.

## 7. Create production secrets

Create a local `.env` file on the VM:

```sh
cd /opt/venue-booking-system
nano .env
```

Add the following, replacing the values:

```dotenv
MYSQL_ROOT_PASSWORD=replace-with-a-long-random-password
JWT_SECRET_KEY=replace-with-a-long-random-jwt-secret
PUBLIC_IP=20.10.30.40
```

Generate random secrets with:

```sh
openssl rand -base64 48
openssl rand -base64 32
```

Protect the file:

```sh
chmod 600 .env
```

This `.env` file must remain on the VM and must not be committed to GitHub.

## 8. Create a production Compose override

The existing Compose file contains development URLs and a development JWT secret. Create an override file:

```sh
nano docker-compose.azure.yml
```

Add:

```yaml
services:
    api:
        environment:
            ASPNETCORE_ENVIRONMENT: Production
            FrontendSettings__ApiBaseUrl: http://${PUBLIC_IP}:5298/api
            JwtSettings__SecretKey: ${JWT_SECRET_KEY}
            JwtSettings__Issuer: VenueBookingSystem.Api
            JwtSettings__Audience: VenueBookingSystem.Client
            JwtSettings__ExpiryMinutes: 5
            JwtSettings__RefreshTokenExpiryDays: 7
            EmailSettings__VerificationBaseUrl: http://${PUBLIC_IP}:5298/api/emailverification/verify
            EmailSettings__EmailVerifiedRedirectUrl: http://${PUBLIC_IP}:5000/Home/EmailVerified
            EmailSettings__EmailVerificationFailedRedirectUrl: http://${PUBLIC_IP}:5000/Home/EmailVerificationFailed
            EmailSettings__PasswordResetBaseUrl: http://${PUBLIC_IP}:5000/reset-password

    web:
        environment:
            ASPNETCORE_ENVIRONMENT: Production
            ApiSettings__BaseUrl: http://api:8080/api/
            FrontendSettings__ApiBaseUrl: http://${PUBLIC_IP}:5298/api
            JwtSettings__SecretKey: ${JWT_SECRET_KEY}
            JwtSettings__Issuer: VenueBookingSystem.Api
            JwtSettings__Audience: VenueBookingSystem.Client
            JwtSettings__ExpiryMinutes: 5
            JwtSettings__RefreshTokenExpiryDays: 7
```

Replace `20.10.30.40` in `.env` with the actual VM public IP.

The original Compose file uses `MYSQL_ROOT_PASSWORD` for the database connection, so the value in `.env` is used automatically.

## 9. Verify the Compose configuration

Before starting the containers:

```sh
docker compose \
    --env-file .env \
    -f docker-compose.yml \
    -f docker-compose.azure.yml \
    config
```

Check that:

- The database password is populated.
- The JWT secret is populated.
- URLs use the correct public IP.
- The development JWT secret is not present.

## 10. Build and start the application

Run:

```sh
docker compose \
    --env-file .env \
    -f docker-compose.yml \
    -f docker-compose.azure.yml \
    up -d --build
```

Check the containers:

```sh
docker compose \
    --env-file .env \
    -f docker-compose.yml \
    -f docker-compose.azure.yml \
    ps
```

View API logs:

```sh
docker compose \
    --env-file .env \
    -f docker-compose.yml \
    -f docker-compose.azure.yml \
    logs -f api
```

Press `Ctrl+C` to stop viewing logs. This does not stop the containers.

## 11. Test the API

Open the following URL from your local computer:

```text
http://20.10.30.40:5298/api/health
```

The health endpoint is implemented by the API health controller at `/api/health` and checks the API, database, and cache status.

If the endpoint is unavailable, inspect the logs:

```sh
docker compose \
    --env-file .env \
    -f docker-compose.yml \
    -f docker-compose.azure.yml \
    logs api
```

Common causes include:

- Incorrect MySQL password
- The database container is still starting
- Azure port `5298` is not allowed
- An incorrect connection string
- Insufficient VM memory

## 12. Open the web application

Open:

```text
http://20.10.30.40:5000
```

The frontend should use the API URL:

```text
http://20.10.30.40:5298/api
```

The current API CORS configuration allows requests broadly, which is suitable only for a temporary demonstration. For a real deployment, restrict CORS to the actual web application origin.

## 13. Check database and container status

List running containers:

```sh
docker ps
```

Check resource usage:

```sh
docker stats
```

Check database logs:

```sh
docker compose \
    --env-file .env \
    -f docker-compose.yml \
    -f docker-compose.azure.yml \
    logs db
```

Check all application logs:

```sh
docker compose \
    --env-file .env \
    -f docker-compose.yml \
    -f docker-compose.azure.yml \
    logs --tail=200
```

## 14. Update the deployment after a GitHub push

After pushing changes to the `main` branch, update the VM manually:

```sh
cd /opt/venue-booking-system
git pull origin main

docker compose \
    --env-file .env \
    -f docker-compose.yml \
    -f docker-compose.azure.yml \
    up -d --build
```

The MySQL data is stored in the Docker volume defined by the Compose file, so rebuilding the application does not normally delete the database.

Do not run `docker compose down -v` unless you intentionally want to delete the database and uploaded files.

## 15. Optional CircleCI deployment

Once the manual deployment works, CircleCI can automate it:

```text
GitHub push
    ↓
CircleCI
    ├── Restore .NET dependencies
    ├── Build
    ├── Run tests
    └── SSH to Azure VM
            ├── git pull
            └── docker compose up -d --build
```

Store these as CircleCI project secrets:

```text
AZURE_VM_HOST
AZURE_VM_USER
AZURE_VM_SSH_KEY
```

The remote deployment command is:

```sh
cd /opt/venue-booking-system
git pull origin main
docker compose --env-file .env -f docker-compose.yml -f docker-compose.azure.yml up -d --build
```

Do not store `.env` or the private SSH key in the GitHub repository.

## 16. Recommended cleanup

For a temporary academic demonstration:

1. Use a static public IP.
2. Open only ports `22`, `5000`, and `5298`.
3. Never expose port `3307` in the Azure network security group.
4. Use new JWT and database secrets.
5. Do not use the development secret from `docker-compose.yml`.
6. Back up the database if the data matters.
7. Stop or delete the VM after the demonstration.

To delete the entire resource group with Azure CLI:

```sh
az group delete \
    --name venue-booking-rg \
    --yes \
    --no-wait
```

Verify that the resource group contains only resources belonging to this project before running the command.
