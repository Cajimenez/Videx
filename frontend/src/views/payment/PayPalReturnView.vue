<template>
  <div class="paypal-return-wrap">
    <div class="paypal-return-card">
      <div v-if="loading" class="text-center">
        <div class="spinner-border mb-3" style="color:var(--gold);"></div>
        <p class="text-muted">{{ $t('subscription.confirmingSubscription') }}</p>
      </div>
      <div v-else-if="success" class="text-center">
        <div class="return-icon return-icon--success mb-3">
          <i class="bi bi-check-lg"></i>
        </div>
        <h3 class="fw-bold mb-2" style="color:#fff;">{{ $t('subscription.subscriptionActivated') }}</h3>
        <p class="text-muted mb-4">Your plan is now active. Start uploading videos!</p>
        <RouterLink to="/dashboard/subscription" class="btn btn-videx-primary px-5 fw-bold">
          {{ $t('dashboard.subscription') }}
        </RouterLink>
      </div>
      <div v-else class="text-center">
        <div class="return-icon return-icon--error mb-3">
          <i class="bi bi-x-lg"></i>
        </div>
        <h3 class="fw-bold mb-2" style="color:#fff;">{{ $t('subscription.failed') }}</h3>
        <p class="text-muted mb-4">{{ error }}</p>
        <RouterLink to="/dashboard/subscription" class="btn px-5 fw-bold"
          style="background:var(--bg3);border:1px solid var(--border2);color:var(--text);">
          {{ $t('subscription.subscribeNow') }}
        </RouterLink>
      </div>
    </div>
  </div>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import { useRoute } from 'vue-router'
import { subscriptionApi } from '@/api/subscriptions'
import { useI18n } from 'vue-i18n'

const route = useRoute()
const { t } = useI18n()
const loading = ref(true)
const success = ref(false)
const error = ref('')

onMounted(async () => {
  // PayPal returns subscription_id, token, and our custom videx_sub_id appended by the backend
  const externalSubscriptionId = route.query.subscription_id
  const videxSubId = route.query.videx_sub_id

  if (!externalSubscriptionId) {
    error.value = t('subscription.failed')
    loading.value = false
    return
  }

  try {
    await subscriptionApi.confirmPayPal({
      externalSubscriptionId: externalSubscriptionId,
      subscriptionId: videxSubId || '00000000-0000-0000-0000-000000000000'
    })
    success.value = true
  } catch (e) {
    error.value = e.response?.data?.error || t('subscription.failed')
  } finally {
    loading.value = false
  }
})
</script>

<style scoped>
.paypal-return-wrap {
  min-height: 60vh;
  display: flex; align-items: center; justify-content: center;
  padding: 60px 20px;
}
.paypal-return-card {
  background: var(--bg2);
  border: 1px solid var(--border);
  border-radius: var(--radius-lg);
  padding: 3rem 2.5rem;
  max-width: 460px;
  width: 100%;
  box-shadow: 0 24px 80px rgba(0,0,0,.5);
}
.return-icon {
  width: 80px; height: 80px;
  border-radius: 50%;
  display: flex; align-items: center; justify-content: center;
  font-size: 2.2rem;
  margin: 0 auto;
}
.return-icon--success {
  background: rgba(52,211,153,.12);
  border: 2px solid rgba(52,211,153,.3);
  color: #34d399;
}
.return-icon--error {
  background: rgba(220,53,69,.12);
  border: 2px solid rgba(220,53,69,.25);
  color: #f87171;
}
</style>
