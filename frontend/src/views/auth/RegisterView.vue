<template>
  <div class="auth-wrapper">
    <div class="auth-card">
      <div class="text-center mb-4">
        <div class="auth-logo mb-1"><i class="bi bi-play-circle-fill me-2"></i>VidexCr</div>
        <h5 class="fw-bold" style="color:#fff;">{{ $t('auth.createAccountTitle') }}</h5>
        <p class="text-muted small">{{ $t('auth.joinThousands') }}</p>
      </div>

      <div class="alert alert-danger" v-if="errors.length">
        <ul class="mb-0 ps-3">
          <li v-for="e in errors" :key="e">{{ e }}</li>
        </ul>
      </div>

      <form @submit.prevent="handleRegister">
        <div class="row g-3 mb-3">
          <div class="col-6">
            <label class="form-label fw-semibold">{{ $t('auth.firstName') }}</label>
            <input type="text" class="form-control" v-model="form.firstName" required />
          </div>
          <div class="col-6">
            <label class="form-label fw-semibold">{{ $t('auth.lastName') }}</label>
            <input type="text" class="form-control" v-model="form.lastName" required />
          </div>
        </div>
        <div class="mb-3">
          <label class="form-label fw-semibold">{{ $t('auth.email') }}</label>
          <input type="email" class="form-control" v-model="form.email" required />
        </div>
        <div class="mb-3">
          <label class="form-label fw-semibold">{{ $t('auth.iAm') }}</label>
          <div class="d-flex gap-3">
            <div v-for="r in roles" :key="r.value"
              class="role-card flex-fill p-3 rounded-3 text-center"
              :class="{ 'role-card--active': form.role === r.value, 'border-primary': form.role === r.value }"
              @click="form.role = r.value">
              <i :class="r.icon" class="d-block mb-1 fs-4"></i>
              <small class="fw-semibold">{{ $t(r.labelKey) }}</small>
            </div>
          </div>
        </div>
        <div class="mb-3">
          <label class="form-label fw-semibold">{{ $t('auth.password') }}</label>
          <input type="password" class="form-control" v-model="form.password" required minlength="8" />
        </div>
        <div class="mb-4">
          <label class="form-label fw-semibold">{{ $t('auth.confirmPassword') }}</label>
          <input type="password" class="form-control" v-model="form.confirmPassword" required />
        </div>
        <button type="submit" class="btn btn-videx-primary w-100 py-3 fw-bold" :disabled="loading">
          <span v-if="loading" class="spinner-border spinner-border-sm me-2"></span>
          {{ $t('auth.createAccount') }}
        </button>
      </form>

      <p class="text-center text-muted mt-4 mb-0 small">
        {{ $t('auth.haveAccount') }}
        <RouterLink to="/login" class="fw-semibold text-decoration-none" style="color:var(--gold);">{{ $t('auth.signInLink') }}</RouterLink>
      </p>
    </div>
  </div>
</template>

<script setup>
import { ref, reactive } from 'vue'
import { useRouter } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import { useI18n } from 'vue-i18n'

const router = useRouter()
const auth = useAuthStore()
const { t } = useI18n()

const form = reactive({
  firstName: '', lastName: '', email: '',
  password: '', confirmPassword: '', role: 'Client'
})
const loading = ref(false)
const errors = ref([])

const roles = [
  { value: 'BusinessOwner', labelKey: 'auth.roleOwner', icon: 'bi bi-shop' },
  { value: 'Client', labelKey: 'auth.roleClient', icon: 'bi bi-person-fill' }
]

async function handleRegister() {
  loading.value = true
  errors.value = []
  try {
    const data = await auth.register(form)
    if (data.role === 'BusinessOwner') router.push('/dashboard')
    else router.push('/videos')
  } catch (e) {
    errors.value = e.response?.data?.errors || [e.response?.data?.error || t('auth.registrationFailed')]
  } finally {
    loading.value = false
  }
}
</script>

<style scoped>
.role-card {
  background: var(--bg3);
  border: 1px solid var(--border2);
  color: var(--muted);
  cursor: pointer;
  transition: border-color .2s, color .2s, background .2s;
}
.role-card:hover {
  border-color: rgba(240,165,0,.35);
  color: var(--text);
}
.role-card--active {
  background: rgba(240,165,0,.08);
  border-color: var(--gold) !important;
  color: var(--gold) !important;
}
</style>
