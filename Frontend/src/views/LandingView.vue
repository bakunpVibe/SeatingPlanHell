<template>
  <div class="landing-container">
    <div class="hero glass-panel">
      <h1 class="brand-title">Seating Plan <span class="accent-text">Hell</span></h1>
      <p class="tagline">Przetrwaj planowanie wesela bez rozlewu krwi.</p>
      
      <div class="features">
        <div class="feature"><span class="emoji">📐</span> Interaktywna Sala 2D</div>
        <div class="feature"><span class="emoji">💔</span> Matryca Konfliktów</div>
        <div class="feature"><span class="emoji">🚨</span> Radar Zagrożeń Live</div>
      </div>

      <div class="auth-section">
        <GoogleLogin :callback="handleLogin" prompt>
          <button class="btn-primary google-btn">
            <svg viewBox="0 0 24 24" class="google-icon"><path fill="currentColor" d="M22.56 12.25c0-.78-.07-1.53-.2-2.25H12v4.26h5.92c-.26 1.37-1.04 2.53-2.21 3.31v2.77h3.57c2.08-1.92 3.28-4.74 3.28-8.09z"/><path fill="#34A853" d="M12 23c2.97 0 5.46-.98 7.28-2.66l-3.57-2.77c-.98.66-2.23 1.06-3.71 1.06-2.86 0-5.29-1.93-6.16-4.53H2.18v2.84C3.99 20.53 7.7 23 12 23z"/><path fill="#FBBC05" d="M5.84 14.09c-.22-.66-.35-1.36-.35-2.09s.13-1.43.35-2.09V7.07H2.18C1.43 8.55 1 10.22 1 12s.43 3.45 1.18 4.93l2.85-2.22.81-.62z"/><path fill="#EA4335" d="M12 5.38c1.62 0 3.06.56 4.21 1.64l3.15-3.15C17.45 2.09 14.97 1 12 1 7.7 1 3.99 3.47 2.18 7.07l3.66 2.84c.87-2.6 3.3-4.53 6.16-4.53z"/></svg>
            Zaloguj się przez Google
          </button>
        </GoogleLogin>
        
        <p class="dev-note">Tryb Developerski: W celach testowych możesz użyć mock-loginu poniżej (bez weryfikacji prawdziwego konta Google).</p>
        <button class="btn-ghost" @click="devLogin">🕵️ Odpal Dev Login (Bypass)</button>
      </div>
    </div>
  </div>
</template>

<script setup>
import { useRouter } from 'vue-router'
import { useAuthStore } from '../stores/auth'
import axios from 'axios'
import { decodeCredential } from 'vue3-google-login'

const router = useRouter()
const authStore = useAuthStore()

const handleLogin = async (response) => {
  try {
    // We send the raw Google JWT credential to our .NET backend
    const { data } = await axios.post('/api/auth/google', { Credential: response.credential })
    authStore.setAuth(data.token, data.user)
    router.push('/guests')
  } catch (error) {
    console.error("Login failed", error)
    alert("Błąd logowania. Spróbuj testowego Dev Loginu.")
  }
}

const devLogin = async () => {
  try {
    const { data } = await axios.post('/api/auth/dev-login')
    authStore.setAuth(data.token, data.user)
    router.push('/guests')
  } catch(e) {
    console.error(e)
    alert("Dev login failed.")
  }
}
</script>

<style scoped>
.landing-container {
  display: flex;
  align-items: center;
  justify-content: center;
  min-height: 100vh;
  width: 100vw;
  background-image: 
    linear-gradient(rgba(0,0,0,0.7), rgba(0,0,0,0.8)),
    url('https://images.unsplash.com/photo-1519741497674-611481863552?auto=format&fit=crop&q=80');
  background-size: cover;
  background-position: center;
  position: absolute;
  top: 0; left: 0;
  z-index: 1000;
}
.hero {
  text-align: center;
  padding: 4rem;
  max-width: 600px;
  background: rgba(13, 13, 13, 0.85);
  border: 1px solid rgba(201, 168, 76, 0.3);
}
.tagline {
  color: var(--text-muted);
  font-size: 1.2rem;
  margin-top: 0.5rem;
  margin-bottom: 2rem;
}
.features {
  display: flex;
  flex-direction: column;
  gap: 1rem;
  margin-bottom: 3rem;
  text-align: left;
  border-left: 2px solid var(--accent-gold);
  padding-left: 1.5rem;
}
.feature {
  font-size: 1.1rem;
  color: #fff;
}
.auth-section {
  display: flex;
  flex-direction: column;
  gap: 1rem;
  align-items: center;
}
.google-btn {
  font-size: 1.1rem;
  padding: 0.8rem 2rem;
  background: white;
  color: #333;
}
.google-btn:hover { background: #f1f1f1; box-shadow: 0 0 20px rgba(255,255,255,0.2); }
.google-icon { width: 20px; height: 20px; }
.dev-note { font-size: 0.8rem; color: var(--text-muted); margin-top: 1rem; max-width: 80%; }
</style>
