<template>
  <div class="auth-wrapper">
    <div class="auth-card">

      <!-- ── Login form ─────────────────────────────────────────── -->
      <template v-if="!showForgot">
        <div class="text-center mb-4">
          <div class="auth-logo mb-1"><i class="bi bi-play-circle-fill me-2"></i>VidexCr</div>
          <h5 class="fw-bold" style="color:#fff;">{{ $t('auth.welcomeBack') }}</h5>
          <p class="text-muted small">{{ $t('auth.signIn') }}</p>
        </div>

        <div class="alert alert-danger" v-if="error">{{ error }}</div>

        <form @submit.prevent="handleLogin">
          <div class="mb-3">
            <label class="form-label fw-semibold">{{ $t('auth.email') }}</label>
            <input type="email" class="form-control form-control-lg" v-model="form.email"
              placeholder="you@example.com" required />
          </div>
          <div class="mb-3">
            <label class="form-label fw-semibold">{{ $t('auth.password') }}</label>
            <div class="input-group">
              <input :type="showPass ? 'text' : 'password'" class="form-control form-control-lg"
                v-model="form.password" placeholder="••••••••" required />
              <button type="button" class="btn" style="background:var(--bg4);border:1px solid var(--border2);color:var(--muted);" @click="showPass = !showPass">
                <i :class="showPass ? 'bi bi-eye-slash' : 'bi bi-eye'"></i>
              </button>
            </div>
          </div>

          <!-- Forgot password link -->
          <div class="mb-4 text-end">
            <button type="button" class="btn btn-link btn-sm p-0 text-decoration-none forgot-link"
              @click="openForgot">
              {{ $t('auth.forgotPassword') }}
            </button>
          </div>

          <button type="submit" class="btn btn-videx-primary w-100 py-3 fs-6 fw-bold" :disabled="loading">
            <span v-if="loading" class="spinner-border spinner-border-sm me-2"></span>
            {{ $t('auth.signInBtn') }}
          </button>
        </form>

        <p class="text-center text-muted mt-4 mb-0 small">
          {{ $t('auth.noAccount') }}
          <RouterLink to="/register" class="fw-semibold text-decoration-none" style="color:var(--gold);">{{ $t('auth.createOne') }}</RouterLink>
        </p>
      </template>

      <!-- ── Forgot-password panel ──────────────────────────────── -->
      <template v-else>
        <div class="text-center mb-4">
          <div class="auth-logo mb-1"><i class="bi bi-play-circle-fill me-2"></i>VidexCr</div>
          <div class="forgot-icon mb-3">
            <i class="bi bi-envelope-lock"></i>
          </div>
          <h5 class="fw-bold">{{ $t('auth.forgotPasswordTitle') }}</h5>
          <p class="text-muted small">{{ $t('auth.forgotPasswordDesc') }}</p>
        </div>

        <!-- Success state -->
        <div v-if="forgotSent" class="text-center py-2">
          <div class="sent-icon mb-3">
            <i class="bi bi-check-circle-fill text-success" style="font-size:3rem;"></i>
          </div>
          <p class="text-success fw-semibold mb-1">{{ $t('auth.forgotPasswordSent') }}</p>
          <button class="btn btn-videx-primary w-100 py-3 fs-6 fw-bold mt-4" @click="backToLogin">
            {{ $t('auth.backToLogin') }}
          </button>
        </div>

        <!-- Form state -->
        <template v-else>
          <div class="alert alert-danger" v-if="forgotError">{{ forgotError }}</div>

          <form @submit.prevent="handleForgotPassword">
            <div class="mb-4">
              <label class="form-label fw-semibold">{{ $t('auth.forgotPasswordEmail') }}</label>
              <input type="email" class="form-control form-control-lg" v-model="forgotEmail"
                placeholder="you@example.com" required autofocus />
            </div>
            <button type="submit" class="btn btn-videx-primary w-100 py-3 fs-6 fw-bold" :disabled="forgotLoading">
              <span v-if="forgotLoading" class="spinner-border spinner-border-sm me-2"></span>
              {{ $t('auth.forgotPasswordSend') }}
            </button>
          </form>

          <div class="text-center mt-4">
            <button class="btn btn-link btn-sm p-0 text-decoration-none forgot-link" @click="backToLogin">
              <i class="bi bi-arrow-left me-1"></i>{{ $t('auth.backToLogin') }}
            </button>
          </div>
        </template>
      </template>

    </div>
  </div>
</template>

<script setup>
import { ref, reactive, onMounted } from 'vue'
import { useRouter, useRoute } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import { useI18n } from 'vue-i18n'
import { authApi } from '@/api/auth'

const router = useRouter()
const route  = useRoute()
const auth   = useAuthStore()
const { t }  = useI18n()

// ── Login state ──────────────────────────────────────────────────────────
const form     = reactive({ email: '', password: '' })
const loading  = ref(false)
const error    = ref('')
const showPass = ref(false)

async function handleLogin() {
  loading.value = true
  error.value   = ''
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

// ── Forgot-password state ────────────────────────────────────────────────
const showForgot    = ref(false)
const forgotEmail   = ref('')
const forgotLoading = ref(false)
const forgotSent    = ref(false)
const forgotError   = ref('')

function openForgot() {
  forgotEmail.value   = form.email   // pre-fill with whatever they typed
  forgotSent.value    = false
  forgotError.value   = ''
  showForgot.value    = true
}

function backToLogin() {
  showForgot.value  = false
  forgotSent.value  = false
  forgotError.value = ''
}

async function handleForgotPassword() {
  forgotLoading.value = true
  forgotError.value   = ''
  try {
    await authApi.forgotPassword(forgotEmail.value)
    forgotSent.value = true
  } catch {
    forgotError.value = t('auth.forgotPasswordFailed')
  } finally {
    forgotLoading.value = false
  }
}

onMounted(() => {
  if (route.query.forgot === '1') showForgot.value = true
})
</script>

<style scoped>
.forgot-link {
  color: var(--gold);
  font-size: .825rem;
}
.forgot-link:hover { text-decoration: underline !important; }

.forgot-icon { font-size: 2.8rem; color: var(--purple2); }
</style>
