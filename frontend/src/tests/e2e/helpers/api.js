const API = 'http://localhost:5225/api/v1'

export async function registerUser(ctx, { firstName, lastName, email, password, role }) {
  const r = await ctx.post(`${API}/auth/register`, {
    data: { firstName, lastName, email, password, confirmPassword: password, role }
  })
  return r.json()
}

export async function loginUser(ctx, { email, password }) {
  const r = await ctx.post(`${API}/auth/login`, {
    data: { email, password }
  })
  return r.json()
}

export async function createBusiness(ctx, token, data) {
  const r = await ctx.post(`${API}/business`, {
    headers: { Authorization: `Bearer ${token}` },
    data
  })
  return r.json()
}

export async function deleteBusiness(ctx, token, id) {
  try {
    await ctx.delete(`${API}/business/${id}`, {
      headers: { Authorization: `Bearer ${token}` }
    })
  } catch {
    // ignore cleanup errors
  }
}

export function uniqueEmail(prefix = 'test') {
  return `${prefix}_${Date.now()}@e2e.test`
}

/**
 * Register a user and return the auth response (includes token, userId, role, etc.)
 */
export async function registerAndGetAuth(ctx, opts) {
  const data = await registerUser(ctx, opts)
  return data
}

/**
 * Login a user and return the auth response
 */
export async function loginAndGetAuth(ctx, { email, password }) {
  const data = await loginUser(ctx, { email, password })
  return data
}

/**
 * Inject auth data into page localStorage so the Vue app treats the user as logged in.
 * Call this before page.goto().
 */
export async function injectAuth(page, authData) {
  const user = {
    id: authData.userId,
    email: authData.email,
    firstName: authData.firstName,
    lastName: authData.lastName,
    role: authData.role
  }
  await page.addInitScript(({ token, user }) => {
    localStorage.setItem('videx_token', token)
    localStorage.setItem('videx_user', JSON.stringify(user))
  }, { token: authData.token, user })
}
