<template>
  <div class="auth-wrapper">
    <div class="auth-card">
      <div class="text-center mb-4">
        <div class="auth-logo mb-1"><i class="bi bi-play-circle-fill me-2"></i>Videx</div>
        <h5 class="fw-bold">{{ $t('auth.welcomeBack') }}</h5>
        <p class="text-muted small">{{ $t('auth.signIn') }}</p>
      </div>

      <div class="alert alert-danger" v-if="error">{{ error }}</div>

      <form @submit.prevent="handleLogin">
        <div class="mb-3">
          <label class="form-label fw-semibold">{{ $t('auth.email') }}</label>
          <input type="email" class="form-control form-control-lg" v-model="form.email"
            placeholder="you@example.com" required />
        </div>
        <div class="mb-4">
          <label class="form-label fw-semibold">{{ $t('auth.password') }}</label>
          <div class="input-group">
            <input :type="showPass ? 'text' : 'password'" class="form-control form-control-lg"
              v-model="form.password" placeholder="••••••••" required />
            <button type="button" class="btn btn-outline-secondary" @click="showPass = !showPass">
              <i :class="showPass ? 'bi bi-eye-slash' : 'bi bi-eye'"></i>
            </button>
          </div>
        </div>
        <button type="submit" class="btn btn-videx-primary w-100 py-3 fs-6 fw-bold" :disabled="loading">
          <span v-if="loading" class="spinner-border spinner-border-sm me-2"></span>
          {{ $t('auth.signInBtn') }}
        </button>
      </form>

      <p class="text-center text-muted mt-4 mb-0 small">
        {{ $t('auth.noAccount') }}
        <RouterLink to="/register" class="fw-semibold text-decoration-none">{{ $t('auth.createOne') }}</RouterLink>
      </p>
    </div>
  </div>
</template>

<script setup>
import { ref, reactive } from 'vue'
import { useRouter, useRoute } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import { useI18n } from 'vue-i18n'

const router = useRouter()
const route = useRoute()
const auth = useAuthStore()
const { t } = useI18n()

const form = reactive({ email: '', password: '' })
const loading = ref(false)
const error = ref('')
const showPass = ref(false)

async function handleLogin() {
  loading.value = true
  error.value = ''
  try {
    const data = await auth.login(form)
    const redirect = route.query.redirect
    if (redirect) router.push(redirect)
    else if (data.role === 'BusinessOwner') router.push('/dashboard')
    else router.push('/videos')
  } catch (e) {
    error.value = e.response?.data?.error || t('auth.loginFailed')
  } finally {
    loading.value = false
  }
}
</script>
