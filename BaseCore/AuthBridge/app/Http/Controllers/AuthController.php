<?php

namespace App\Http\Controllers;

use Illuminate\Http\Request;

use Laravel\Socialite\Facades\Socialite;
use App\Models\User;
use Illuminate\Support\Facades\Auth;
use Illuminate\Support\Facades\Hash;
use Illuminate\Support\Str;
use Firebase\JWT\JWT;
use Illuminate\Support\Facades\DB;

class AuthController extends Controller
{
    /**
     * Chuyển hướng người dùng sang trang đăng nhập của Google.
     */
    public function redirectToGoogle()
    {
        return Socialite::driver('google')
            ->with(['prompt' => 'select_account'])
            ->redirect();
    }

    /**
     * Xử lý thông tin người dùng từ Google trả về.
     */
    public function handleGoogleCallback()
    {
        try {
            $googleUser = Socialite::driver('google')
                            ->setHttpClient(new \GuzzleHttp\Client(['verify' => false]))
                            ->user();

            $email = $googleUser->email;
            
            // Tìm user theo provider_id hoặc email
            $user = User::where('provider_id', $googleUser->id)
                        ->when($email, function ($query, $email) {
                            return $query->orWhere('email', $email);
                        })
                        ->first();

            if ($user) {
                // Cập nhật thông tin nếu cần
                $user->update([
                    'provider_id' => $googleUser->id,
                    'provider' => 'google',
                    'full_name' => $googleUser->name, // Update name too
                    'avatar_url' => $googleUser->avatar,
                    'avatar' => $googleUser->avatar, // Save to both columns
                ]);
            } else {
                $user = User::create([
                    'full_name' => $googleUser->name,
                    'email' => $email ?? ($googleUser->id . '@google.com'),
                    'provider_id' => $googleUser->id,
                    'provider' => 'google',
                    'avatar_url' => $googleUser->avatar,
                    'avatar' => $googleUser->avatar,
                    'role_id' => 3, // Default to customer
                    'password_hash' => Hash::make(Str::random(24)),
                ]);
            }

            Auth::login($user);

            $token = $this->generateJwtToken($user);

            $frontendUrl = "http://localhost:3001/login-success";
            $params = http_build_query([
                'id' => $user->user_id,
                'name' => $user->full_name,
                'email' => $user->email,
                'avatar' => $user->avatar_url,
                'token' => $token,
            ]);

            return redirect($frontendUrl . '?' . $params);

        } catch (\Exception $e) {
            return redirect('http://localhost:3001/login?error=' . urlencode($e->getMessage()));
        }
    }

    public function redirectToFacebook()
    {
        return Socialite::driver('facebook')
            ->redirect();
    }

    /**
     * Xử lý thông tin người dùng từ Facebook trả về.
     */
    public function handleFacebookCallback()
    {
        try {
            $facebookUser = Socialite::driver('facebook')
                            ->setHttpClient(new \GuzzleHttp\Client(['verify' => false]))
                            ->user();

            $email = $facebookUser->email;

            $user = User::where('provider_id', $facebookUser->id)
                        ->when($email, function ($query, $email) {
                            return $query->orWhere('email', $email);
                        })
                        ->first();

            if ($user) {
                $user->update([
                    'provider_id' => $facebookUser->id,
                    'provider' => 'facebook',
                    'full_name' => $facebookUser->name, // Update name too
                    'avatar_url' => $facebookUser->avatar,
                    'avatar' => $facebookUser->avatar, // Save to both columns
                ]);
            } else {
                $user = User::create([
                    'full_name' => $facebookUser->name,
                    'email' => $email ?? ($facebookUser->id . '@facebook.com'),
                    'provider_id' => $facebookUser->id,
                    'provider' => 'facebook',
                    'avatar_url' => $facebookUser->avatar,
                    'avatar' => $facebookUser->avatar,
                    'role_id' => 3, // Default to customer
                    'password_hash' => Hash::make(Str::random(24)),
                ]);
            }

            Auth::login($user);

            $token = $this->generateJwtToken($user);

            $frontendUrl = "http://localhost:3001/login-success";
            $params = http_build_query([
                'id' => $user->user_id,
                'name' => $user->full_name,
                'email' => $user->email,
                'avatar' => $user->avatar_url,
                'token' => $token,
            ]);

            return redirect($frontendUrl . '?' . $params);

        } catch (\Exception $e) {
            return redirect('http://localhost:3001/login?error=' . urlencode($e->getMessage()));
        }
    }

    /**
     * Generate a JWT token compatible with BaseCore.AuthService.
     */
    private function generateJwtToken($user)
    {
        $secretKey = env('JWT_SECRET', 'YourSecretKeyForAuthenticationShouldBeLongEnough');
        $expirationMinutes = env('JWT_EXPIRE', 480);
        
        $roleName = $this->resolveRoleName($user->role_id ?? 1);

        $payload = [
            'http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name' => $user->email,
            'http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier' => (string)$user->user_id,
            'http://schemas.microsoft.com/ws/2008/06/identity/claims/role' => $roleName,
            'nbf' => time(),
            'exp' => time() + ($expirationMinutes * 60),
            'iat' => time(),
        ];

        return JWT::encode($payload, $secretKey, 'HS256');
    }

    /**
     * Resolve role name from role_id.
     */
    private function resolveRoleName($roleId)
    {
        try {
            $role = DB::table('roles')->where('role_id', $roleId)->first();
            return $role ? $role->role_name : 'customer';
        } catch (\Exception $e) {
            return 'customer';
        }
    }
}
