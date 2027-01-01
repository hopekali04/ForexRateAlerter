import './assets/main.css'
import './assets/apple-styles.css'

import { createApp } from 'vue'
import { createPinia } from 'pinia'

import App from './App.vue'
import router from './router'
import axios from 'axios'
import { useAuthStore } from './stores/auth'

const app = createApp(App)

app.use(createPinia())
app.use(router)

// An expired or revoked session: send the user to sign in again instead of showing empty pages
axios.interceptors.response.use(undefined, (error) => {
  const auth = useAuthStore()
  if (error.response?.status === 401 && auth.token) {
    auth.logout()
    router.push({ name: 'login', query: { reason: 'expired' } })
  }
  return Promise.reject(error)
})

app.mount('#app')
