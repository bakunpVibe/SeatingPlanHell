import { createApp } from 'vue'
import { createPinia } from 'pinia'
import vue3GoogleLogin from 'vue3-google-login'
import axios from 'axios'
import App from './App.vue'
import router from './router'
import './assets/style.css'

const app = createApp(App)
const pinia = createPinia()

app.use(pinia)
app.use(router)

// ClientID for Development (Placeholder)
app.use(vue3GoogleLogin, {
    clientId: '1234567890-mockclientid.apps.googleusercontent.com'
})

// Axios Interceptor for JWT
axios.interceptors.request.use(config => {
    const token = localStorage.getItem('token')
    if (token) {
        config.headers.Authorization = `Bearer ${token}`
    }
    return config
})

app.mount('#app')
