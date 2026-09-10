import base64
import json
import hmac
import hashlib
import time

# JWT Configuration
key = "your-super-secret-key-must-be-at-least-32-chars!".encode('utf-8')
header = {"alg": "HS256", "typ": "JWT"}
payload = {
    "sub": "11111111-2222-3333-4444-555555555555", # Dummy NhanSuId
    "http://schemas.microsoft.com/ws/2008/06/identity/claims/role": "Admin",
    "iss": "SchoolManagementSystem",
    "aud": "SchoolManagementSystem",
    "exp": int(time.time()) + 3600 * 24 * 365 # Valid for 1 year
}

def base64url_encode(data):
    return base64.urlsafe_b64encode(data).rstrip(b'=').decode('utf-8')

header_b64 = base64url_encode(json.dumps(header).encode('utf-8'))
payload_b64 = base64url_encode(json.dumps(payload).encode('utf-8'))

message = f"{header_b64}.{payload_b64}"
signature = hmac.new(key, message.encode('utf-8'), hashlib.sha256).digest()
signature_b64 = base64url_encode(signature)

token = f"{message}.{signature_b64}"
print(token)
